using GTranslate.Translators;

namespace WebAPI.Services;

public class TranslateService
{
    private readonly GoogleTranslator _translator;
    private readonly ILogger<TranslateService> _logger;

    public TranslateService(ILogger<TranslateService> logger) : this(logger, new GoogleTranslator()) { }

    protected TranslateService(ILogger<TranslateService> logger, GoogleTranslator translator)
    {
        _logger = logger;
        _translator = translator;
    }

    // Công dụng: dịch nội dung thuyết minh sang ngôn ngữ đích, fallback về text gốc nếu dịch lỗi.
    public virtual async Task<(string Text, bool Succeeded)> TranslateAsync(string text, string fromLang, string toLang)
    {
        try
        {
            // Fix lại mã ngôn ngữ cho đúng chuẩn GTranslate
            string targetLang = toLang.ToLower() switch
            {
                "zh" => "zh-CN",
                _ => toLang
            };

            var result = await _translator.TranslateAsync(text, targetLang, fromLang);
            return (result.Translation, true);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Translation service failed from {SourceLanguage} to {TargetLanguage}", fromLang, toLang);
            return (text, false);
        }
    }
}
