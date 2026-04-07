using System.Threading.Tasks;
using PiiMaskingFunction.Models;

namespace PiiMaskingFunction.Services;

public interface IPiiMaskingService
{
    Task<MaskResponse> MaskPiiAsync(string transcript, string language);
}
