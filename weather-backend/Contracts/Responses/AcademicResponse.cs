using System;
using weather_backend.Models;

namespace weather_backend.Contracts.Responses
{
    /// <summary>
    /// An academic as returned by <c>GET /academic</c>. The <see cref="Academic"/> row keeps the table's
    /// column names so Dapper can map it; this is the shape callers see.
    /// </summary>
    public sealed record AcademicResponse
    {
        public required int AcademicNumber { get; init; }
        public required int DepartmentNumber { get; init; }
        public string? FamilyName { get; init; }
        public string? GivenName { get; init; }
        public string? Initials { get; init; }
        public string? Title { get; init; }

        public static AcademicResponse From(Academic academic)
        {
            ArgumentNullException.ThrowIfNull(academic);

            return new AcademicResponse
            {
                AcademicNumber = academic.ACNUM,
                DepartmentNumber = academic.DEPTNUM,
                FamilyName = academic.FAMNAME,
                GivenName = academic.GIVENAME,
                Initials = academic.INITIALS,
                Title = academic.TITLE
            };
        }
    }
}
