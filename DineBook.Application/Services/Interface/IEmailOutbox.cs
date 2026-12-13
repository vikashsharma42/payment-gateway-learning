using DineBook.Email.EmailModels;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Application.Services.Interface
{
    // Adds an email to the outbox as part of the caller's unit of work. Nothing is sent and nothing is saved here.
    public interface IEmailOutbox
    {
        Task EnqueueAsync(BaseEmailModel model, CancellationToken ct = default);
    }
}
