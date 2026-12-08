using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace weather_backend.Services.Interfaces
{
    public interface ILanguageTranslatorService
    {
        /// <summary>
        /// Translates Assets/en.json into each supported language with AWS Translate, writing the results to
        /// Assets/Generated. Every call spends AWS Translate credits.
        /// </summary>
        /// <returns>The paths of the generated language files.</returns>
        Task<IReadOnlyList<string>> GenerateLanguageFileAsync(CancellationToken cancellationToken = default);
    }
}
