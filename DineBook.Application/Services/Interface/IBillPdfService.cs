using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Application.Services.Interface
{
    // Builds the PDF bill of one booking. Only the account that owns the booking gets a bill. Null when the booking
    // is not found, belongs to someone else, or has no food order to bill.
    public interface IBillPdfService
    {
        Task<BillFile> GenerateReservationBillAsync(long customerId, string reservationCode, CancellationToken ct = default);
    }

    // A bill file ready to download
    public sealed record BillFile(byte[] Content, string FileName);
}
