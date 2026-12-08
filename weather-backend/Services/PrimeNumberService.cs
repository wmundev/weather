using System;
using System.Linq;
using System.Runtime.InteropServices;
using weather_backend.Services.Interfaces;

namespace weather_backend.Services
{
    public sealed class PrimeNumberService : IPrimeNumberService
    {
        public bool IsPrime(int number)
        {
            // Primes are greater than 1 by definition; 0 and negatives used to fall through as prime.
            if (number < 2)
            {
                return false;
            }

            // Trial division only needs to reach the square root: any factor above it pairs with one
            // below. Counting all the way to the number itself kept a request thread busy for billions of
            // iterations on a large prime. i <= number / i is the overflow-safe form of i * i <= number.
            var isPrime = true;
            for (var i = 2; i <= number / i; i++)
            {
                if (number % i == 0)
                {
                    isPrime = false;
                    break;
                }
            }

            return isPrime;
        }

        public int FindMaxOfSeededRandomList()
        {
            Random rng = new(80000);
            var Size = 10000;
            var items = Enumerable.Range(1, Size).Select(x => rng.Next()).ToList();

            int max = 0;
            foreach (var item in CollectionsMarshal.AsSpan(items))
            {
                if (max < item)
                {
                    max = item;
                }
            }

            return max;
        }
    }
}
