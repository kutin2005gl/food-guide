import { createServer, request } from 'node:http';

export function createApiProxy(apiUrl) {
  const target = new URL(apiUrl);
  let poiMode = 'live';
  let pendingPois = [];
  const tourWrites = [];

  function respondToPoiList(response, mode) {
    if (mode === 'error') {
      response.writeHead(503).end();
    } else {
      response.writeHead(200, { 'content-type': 'application/json' }).end('[]');
    }
  }

  return createServer((incoming, outgoing) => {
    const { pathname, searchParams } = new URL(incoming.url, apiUrl);
    if (incoming.method === 'PUT' && pathname === '/__e2e/pois') {
      const mode = searchParams.get('mode');
      if (!['loading', 'empty', 'error', 'live'].includes(mode)) {
        outgoing.writeHead(400).end();
        return;
      }
      poiMode = mode;
      if (mode !== 'loading') {
        for (const response of pendingPois) respondToPoiList(response, mode);
        pendingPois = [];
      }
      outgoing.writeHead(204).end();
      return;
    }
    if (incoming.method === 'GET' && pathname === '/__e2e/tour-writes') {
      outgoing.writeHead(200, { 'content-type': 'application/json' }).end(JSON.stringify(tourWrites));
      return;
    }
    if (incoming.method === 'GET' && pathname.toLowerCase() === '/api/poi' && poiMode !== 'live') {
      if (poiMode === 'loading') pendingPois.push(outgoing);
      else respondToPoiList(outgoing, poiMode);
      return;
    }

    const upstream = request(target, {
      path: incoming.url,
      method: incoming.method,
      headers: { ...incoming.headers, host: target.host },
    }, response => {
      if (['POST', 'PUT'].includes(incoming.method) && /^\/api\/tour(?:\/\d+)?$/i.test(pathname)) {
        const chunks = [];
        response.on('data', chunk => chunks.push(chunk));
        response.on('end', () => {
          tourWrites.push({
            method: incoming.method,
            status: response.statusCode,
            body: Buffer.concat(chunks).toString('utf8'),
          });
        });
      }
      outgoing.writeHead(response.statusCode, response.headers);
      response.pipe(outgoing);
    });
    upstream.on('error', () => {
      if (!outgoing.headersSent) outgoing.writeHead(502);
      outgoing.end();
    });
    outgoing.on('close', () => upstream.destroy());
    incoming.pipe(upstream);
  });
}
