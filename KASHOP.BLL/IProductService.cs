using KASHOP.BLL.Common;
using KASHOP.DAL.DTO.Requests;
using KASHOP.DAL.DTO.Responses;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KASHOP.BLL
{
    public interface IProductService
    {
        Task<List<ProductResponse>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<Result<ProductResponse?>> GetByIdAsync(int id, CancellationToken cancellationToken = default);
        Task<Result<bool>> CreateAsync(ProductRequest request, CancellationToken cancellationToken = default);
        Task<Result<bool>> UpdateAsync(int Id, ProductRequest request, CancellationToken cancellationToken = default);
        Task<Result<bool>> DeleteAsync(int Id, CancellationToken cancellationToken = default);
    }
}
