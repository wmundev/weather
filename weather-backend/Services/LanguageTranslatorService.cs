using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Amazon.Translate;
using Amazon.Translate.Model;
using Microsoft.Extensions.Logging;
using weather_backend.Services.Interfaces;

namespace weather_backend.Services
{
    public class LanguageTranslatorService : ILanguageTranslatorService
    {
        private const string SourceLanguageCode = "en";
        private const string DefaultSourceFilePath = "Assets/en.json";
        private const string DefaultOutputDirectory = "Assets/Generated";

        // Placeholders such as {name} must survive translation, so they are wrapped in a span AWS Translate is
        // told to leave alone, then unwrapped again afterwards.
        private const string DoNotTranslateOpenTag = "<span translate=no>";
        private const string DoNotTranslateCloseTag = "</span>";

        // The generated files are mostly non-Latin text read and diffed by people, so non-ASCII characters are
        // written as-is rather than as \uXXXX escapes, which the shared Constants options would produce. One cached
        // instance rather than one per call, for the same metadata-cache reason as the Constants options.
        private static readonly JsonSerializerOptions LanguageFileJsonOptions = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

        private readonly IAmazonTranslate _translateClient;
        private readonly ILogger<LanguageTranslatorService> _logger;

        public LanguageTranslatorService(IAmazonTranslate translateClient, ILogger<LanguageTranslatorService> logger)
        {
            _translateClient = translateClient ?? throw new ArgumentNullException(nameof(translateClient));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        private async Task<string> TranslateTextAsync(string text, string sourceLanguageCode, string targetLanguageCode,
            CancellationToken cancellationToken)
        {
            var translateRequest = new TranslateTextRequest { Text = text, SourceLanguageCode = sourceLanguageCode, TargetLanguageCode = targetLanguageCode };

            var translateResponse = await _translateClient.TranslateTextAsync(translateRequest, cancellationToken);
            var translatedText = translateResponse.TranslatedText;
            return translatedText;
        }


        public Task<IReadOnlyList<string>> GenerateLanguageFileAsync(CancellationToken cancellationToken = default)
        {
            return GenerateLanguageFileAsync(DefaultSourceFilePath, DefaultOutputDirectory, cancellationToken);
        }

        /// <summary>
        /// Translates every string in <paramref name="sourceFilePath"/>, a flat JSON object of English strings, into
        /// each allow-listed language and writes one <c>{language}.json</c> per language into <paramref name="outputDirectory"/>.
        /// </summary>
        /// <returns>The paths of the generated files.</returns>
        /// <exception cref="InvalidDataException">The source file holds JSON <c>null</c> rather than an object.</exception>
        public async Task<IReadOnlyList<string>> GenerateLanguageFileAsync(string sourceFilePath, string outputDirectory,
            CancellationToken cancellationToken = default)
        {
            Dictionary<string, string>? sourceStrings;
            await using (var sourceStream = File.OpenRead(sourceFilePath))
            {
                sourceStrings = await JsonSerializer.DeserializeAsync<Dictionary<string, string>>(sourceStream, cancellationToken: cancellationToken);
            }

            if (sourceStrings == null)
            {
                throw new InvalidDataException($"Language source file '{sourceFilePath}' does not contain a JSON object of strings.");
            }

            // See https://en.wikipedia.org/wiki/Languages_used_on_the_Internet
            List<string> allowedLanguages = new List<string>()
            {
                "zh",
                "zh-TW",
                "es",
                // "es-MX",
                "ja",
                "pt",
                //  "pt-PT",
                "de",
                "ar",
                "fr",
                // "fr-CA",
                "ru",
                "ko",
                "hi",
                "ms",
                "tr",
                "fa",
                "vi",
                "it"
            };


            Directory.CreateDirectory(outputDirectory);

            var generatedFilePaths = new List<string>();

            foreach (var language in Constants.LANGUAGE_CODE)
            {
                if (allowedLanguages.Contains(language))
                // if (language == "de")
                {
                    var languageFilePathToGenerate = $"{outputDirectory}/{language}.json";
                    var translatedStrings = new Dictionary<string, string>();

                    foreach (var (key, textToTranslate) in sourceStrings)
                    {
                        // if (textToTranslate.Contains("Conduct"))
                        // {
                        var textWithOpenTags = textToTranslate.Replace("{", DoNotTranslateOpenTag);
                        var textWithProtectedPlaceholders = textWithOpenTags.Replace("}", DoNotTranslateCloseTag);
                        _logger.LogDebug("Translating into {LanguageCode}", language);
                        var translatedText = await TranslateTextAsync(textWithProtectedPlaceholders, SourceLanguageCode, language, cancellationToken);

                        var translatedTextWithPlaceholders = translatedText.Replace(DoNotTranslateOpenTag, " {").Replace(DoNotTranslateCloseTag, "}");
                        _logger.LogDebug("Translated {PropertyKey} into {LanguageCode}", key, language);

                        translatedStrings.Add(key, translatedTextWithPlaceholders);
                        // }
                    }

                    await using var languageFileStream = File.Create(languageFilePathToGenerate);
                    await JsonSerializer.SerializeAsync(languageFileStream, translatedStrings, LanguageFileJsonOptions, cancellationToken);
                    generatedFilePaths.Add(languageFilePathToGenerate);
                }
            }

            return generatedFilePaths;
        }
    }
}
