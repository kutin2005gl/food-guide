import { spawn, spawnSync } from 'node:child_process';
import { randomBytes } from 'node:crypto';
import { mkdtemp, rm } from 'node:fs/promises';
import { createServer } from 'node:http';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import { setTimeout as delay } from 'node:timers/promises';
import { fileURLToPath } from 'node:url';
import { createApiProxy } from './api-proxy.mjs';

const root = fileURLToPath(new URL('../../', import.meta.url));
const host = '127.0.0.1';
const proxyPort = 5843;
const apiUrl = `http://${host}:5841`;
const adminUrl = `http://${host}:5842`;
const proxyUrl = `http://${host}:${proxyPort}`;
const windows = process.platform === 'win32';
const shutdown = new AbortController();
const children = [];
let interrupted;

for (const [signal, code] of [['SIGINT', 130], ['SIGTERM', 143]]) {
  process.once(signal, () => {
    interrupted = code;
    shutdown.abort();
  });
}

function start(command, args, env) {
  shutdown.signal.throwIfAborted();
  const child = spawn(command, args, {
    cwd: root, env, stdio: 'inherit', detached: !windows, windowsHide: true,
  });
  const result = new Promise(resolve => {
    child.once('error', error => resolve({ error }));
    child.once('exit', (code, signal) => resolve({ code, signal }));
  });
  const processInfo = { child, result };
  children.push(processInfo);
  return processInfo;
}

async function stop({ child, result }) {
  if (child.pid) {
    if (windows) {
      if (child.exitCode === null && child.signalCode === null) {
        const kill = spawnSync('taskkill.exe', ['/PID', String(child.pid), '/T', '/F'], {
          stdio: 'ignore', windowsHide: true,
        });
        if (kill.status !== 0) child.kill();
      }
    } else {
      try {
        process.kill(-child.pid, 'SIGKILL');
      } catch (error) {
        if (error.code !== 'ESRCH') throw error;
      }
    }
  }
  await result;
}

function listen(server, port) {
  return new Promise((resolve, reject) => {
    server.once('error', reject);
    server.listen(port, host, () => {
      server.removeListener('error', reject);
      resolve();
    });
  });
}

function close(server) {
  return new Promise(resolve => {
    server.close(resolve);
    server.closeAllConnections();
  });
}

async function waitFor(url, { result }) {
  const deadline = Date.now() + 180_000;
  while (Date.now() < deadline) {
    const exited = await Promise.race([result, delay(200, null, { signal: shutdown.signal })]);
    if (exited) throw exited.error ?? new Error(`Server for ${url} exited: ${exited.code ?? exited.signal}`);

    const signal = AbortSignal.any([shutdown.signal, AbortSignal.timeout(1000)]);
    const response = await fetch(url, { signal }).catch(() => null);
    if (response) {
      await response.body?.cancel();
      if (response.ok) return;
    }
  }
  throw new Error(`Timed out waiting for ${url}`);
}

async function run() {
  const temp = await mkdtemp(join(tmpdir(), 'foodguide-e2e-'));
  const proxy = createApiProxy(apiUrl);
  try {
    await listen(proxy, proxyPort);
    for (const url of [apiUrl, adminUrl]) {
      const probe = createServer();
      await listen(probe, Number(new URL(url).port));
      await close(probe);
    }

    const username = 'e2e-admin';
    const password = randomBytes(18).toString('hex');
    const env = {
      ...process.env,
      ASPNETCORE_ENVIRONMENT: 'Development',
      DOTNET_ENVIRONMENT: 'Development',
      Logging__EventLog__LogLevel__Default: 'None',
    };
    const dotnet = (project, url, overrides) => start('dotnet',
      ['run', '--project', project, '--no-launch-profile', '--disable-build-servers', '--', '--urls', url],
      { ...env, ...overrides });
    const api = dotnet('WebAPI/WebAPI.csproj', apiUrl, {
      ConnectionStrings__DefaultConnection: `Data Source="${join(temp, 'FoodGuide.db')}"`,
      Jwt__Key: randomBytes(32).toString('hex'),
      SeedAdmin__Username: username,
      SeedAdmin__Password: password,
      Logging__LogLevel__Default: 'Warning',
      PublicBaseUrl: apiUrl,
      // Every e2e test logs in from the same IP; keep the production default (10/min) out of the way.
      RequestLimits__LoginPerSourcePerMinute: '1000',
      RequestLimits__LoginTotalPerMinute: '1000',
    });
    await waitFor(`${apiUrl}/swagger/index.html`, api);

    const admin = dotnet('WebAdmin/WebAdmin.csproj', adminUrl, {
      Api__BaseUrl: proxyUrl,
      'Logging__LogLevel__System.Net.Http.HttpClient': 'Warning',
    });
    await waitFor(`${adminUrl}/login`, admin);

    const cli = fileURLToPath(new URL('./node_modules/@playwright/test/cli.js', import.meta.url));
    const config = fileURLToPath(new URL('./playwright.config.ts', import.meta.url));
    const testRun = start(process.execPath, [cli, 'test', '--config', config, ...process.argv.slice(2)], {
      ...process.env,
      E2E_ADMIN_URL: adminUrl,
      E2E_PROXY_URL: proxyUrl,
      // Specs that need rows the API cannot create (POIs waiting for review) insert them here.
      E2E_DB: join(temp, 'FoodGuide.db'),
      E2E_USERNAME: username,
      E2E_PASSWORD: password,
    });
    const signalResult = new Promise(resolve => shutdown.signal.addEventListener('abort', resolve, { once: true }));
    const result = await Promise.race([testRun.result, signalResult]);
    if (!interrupted && result.error) throw result.error;
    return interrupted ?? result.code ?? 1;
  } finally {
    try {
      for (const child of children.reverse()) await stop(child);
    } finally {
      await close(proxy);
      // Only remove the unique directory mkdtemp created under the OS temp directory.
      if (resolve(temp, '..') !== resolve(tmpdir())) throw new Error(`Unexpected temp directory: ${temp}`);
      await rm(temp, { recursive: true, force: true, maxRetries: 5 });
    }
  }
}

try {
  process.exitCode = await run();
} catch (error) {
  if (!interrupted) console.error(error);
  process.exitCode = interrupted ?? 1;
}
