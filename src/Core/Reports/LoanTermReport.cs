using Core.Domain;

namespace Core.Reports;

public static class LoanTermReport
{
    public static IReadOnlyList<OverdueLoanLine> Overdue(
        IEnumerable<Loan> loans,
        DateTime asOf,
        int loanPeriodDays)
    {
        ArgumentNullException.ThrowIfNull(loans);

        if (loanPeriodDays <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(loanPeriodDays),
                loanPeriodDays,
                "Строк видачі має бути додатним.");
        }

        if (loanPeriodDays == ReportService.LoanPeriodDays)
        {
            return ReportService.OverdueLoans(loans, asOf);
        }

        return loans
            .Where(loan =>
                loan.Status == LoanStatus.Open &&
                asOf.Date > loan.IssuedOn.Date.AddDays(loanPeriodDays))
            .OrderBy(loan => loan.IssuedOn)
            .ThenBy(loan => loan.Id, StringComparer.Ordinal)
            .Select(loan => new OverdueLoanLine(
                loan.Id,
                loan.BookCopyId,
                loan.ReaderId,
                loan.IssuedOn,
                loan.IssuedOn.Date.AddDays(loanPeriodDays),
                (asOf.Date - loan.IssuedOn.Date.AddDays(loanPeriodDays)).Days))
            .ToList();
    }
}
