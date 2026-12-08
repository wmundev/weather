using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Amazon.Translate;
using Amazon.Translate.Model;
using NSubstitute;
using weather_backend.Services;
using weather_test.TestHelpers;
using Xunit;

namespace weather_test.Services
{
    public sealed class LanguageTranslatorServiceTest : IDisposable
    {
        private readonly string _workingDirectory = Path.Combine(Path.GetTempPath(), "weather-translator-" + Guid.NewGuid().ToString("N"));
        private readonly IAmazonTranslate _translateClient = Substitute.For<IAmazonTranslate>();

        public LanguageTranslatorServiceTest()
        {
            Directory.CreateDirectory(_workingDirectory);

            // Echo the text back tagged with the target language, keeping the do-not-translate spans intact the
            // way AWS Translate does.
            _translateClient.TranslateTextAsync(Arg.Any<TranslateTextRequest>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    var request = call.Arg<TranslateTextRequest>();
                    return Task.FromResult(new TranslateTextResponse { TranslatedText = $"[{request.TargetLanguageCode}] {request.Text}" });
                });
        }

        public void Dispose()
        {
            Directory.Delete(_workingDirectory, recursive: true);
        }

        private string SourceFile => Path.Combine(_workingDirectory, "en.json");
        private string OutputDirectory => Path.Combine(_workingDirectory, "Generated");

        private LanguageTranslatorService CreateSut()
        {
            return new LanguageTranslatorService(_translateClient, new RecordingLogger<LanguageTranslatorService>());
        }

        [Fact]
        public async Task GenerateLanguageFileAsync_WhenTheSourceHasStrings_ShouldWriteOneFilePerAllowedLanguage()
        {
            await File.WriteAllTextAsync(SourceFile, """{"greeting":"Hello","farewell":"Goodbye"}""");

            var generated = await CreateSut().GenerateLanguageFileAsync(SourceFile, OutputDirectory);

            Assert.Equal(16, generated.Count);
            Assert.All(generated, path => Assert.True(File.Exists(path), path));
            Assert.Contains($"{OutputDirectory}/de.json", generated);
            Assert.DoesNotContain($"{OutputDirectory}/en.json", generated);

            var german = JsonSerializer.Deserialize<Dictionary<string, string>>(await File.ReadAllTextAsync($"{OutputDirectory}/de.json"));
            Assert.Equal(new Dictionary<string, string> { ["greeting"] = "[de] Hello", ["farewell"] = "[de] Goodbye" }, german);
        }

        [Fact]
        public async Task GenerateLanguageFileAsync_WhenTextHasPlaceholders_ShouldProtectThemFromTranslation()
        {
            await File.WriteAllTextAsync(SourceFile, """{"welcome":"Welcome {name}"}""");

            await CreateSut().GenerateLanguageFileAsync(SourceFile, OutputDirectory);

            await _translateClient.Received().TranslateTextAsync(
                Arg.Is<TranslateTextRequest>(request => request.Text == "Welcome <span translate=no>name</span>"),
                Arg.Any<CancellationToken>());
            var german = JsonSerializer.Deserialize<Dictionary<string, string>>(await File.ReadAllTextAsync($"{OutputDirectory}/de.json"));
            // The unwrapping inserts a space before the brace; that is the long-standing output format.
            Assert.Equal("[de] Welcome  {name}", german!["welcome"]);
        }

        [Fact]
        public async Task GenerateLanguageFileAsync_WhenTheTranslationIsNonLatin_ShouldWriteItUnescaped()
        {
            await File.WriteAllTextAsync(SourceFile, """{"greeting":"Hello"}""");
            _translateClient.TranslateTextAsync(Arg.Any<TranslateTextRequest>(), Arg.Any<CancellationToken>())
                .Returns(Task.FromResult(new TranslateTextResponse { TranslatedText = "你好" }));

            await CreateSut().GenerateLanguageFileAsync(SourceFile, OutputDirectory);

            Assert.Equal("""{"greeting":"你好"}""", await File.ReadAllTextAsync($"{OutputDirectory}/zh.json"));
        }

        [Fact]
        public async Task GenerateLanguageFileAsync_WhenTheSourceIsJsonNull_ShouldThrowInvalidDataException()
        {
            await File.WriteAllTextAsync(SourceFile, "null");

            var exception = await Assert.ThrowsAsync<InvalidDataException>(
                () => CreateSut().GenerateLanguageFileAsync(SourceFile, OutputDirectory));

            Assert.Contains(SourceFile, exception.Message, StringComparison.Ordinal);
            await _translateClient.DidNotReceiveWithAnyArgs().TranslateTextAsync(default!, default);
        }

        [Fact]
        public async Task GenerateLanguageFileAsync_WhenCancelled_ShouldStopBeforeTranslating()
        {
            await File.WriteAllTextAsync(SourceFile, """{"greeting":"Hello"}""");
            using var cancellation = new CancellationTokenSource();
            await cancellation.CancelAsync();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => CreateSut().GenerateLanguageFileAsync(SourceFile, OutputDirectory, cancellation.Token));
        }

        [Fact]
        public void Constructor_WhenTheTranslateClientIsNull_ShouldThrow()
        {
            Assert.Throws<ArgumentNullException>(
                () => new LanguageTranslatorService(null!, new RecordingLogger<LanguageTranslatorService>()));
        }
    }
}
