namespace weather_backend.Services.Interfaces
{
    public interface IPrimeNumberService
    {
        /// <summary>
        /// Returns true when <paramref name="number"/> is prime. Anything below 2 is not.
        /// </summary>
        bool IsPrime(int number);

        /// <summary>
        /// Builds a list of 10,000 integers from a fixed-seed <see cref="System.Random"/> and returns the largest.
        /// A span-iteration demo; the result is the same on every call.
        /// </summary>
        int FindMaxOfSeededRandomList();
    }
}
