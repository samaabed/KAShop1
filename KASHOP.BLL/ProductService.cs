using KASHOP.BLL.Common;
using KASHOP.BLL.Settings;
using KASHOP.DAL.DTO.Requests;
using KASHOP.DAL.DTO.Responses;
using KASHOP.DAL.Models;
using KASHOP.DAL.Repositories;
using Mapster;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KASHOP.BLL
{
    public class ProductService : IProductService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IFileService _fileService;
        private readonly ILogger<ProductService> _logger;

        public ProductService(
            IFileService fileService,
            IUnitOfWork  unitOfWork,
            ILogger<ProductService> logger)
        {
            _fileService = fileService;
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        public async Task<Result<bool>> CreateAsync(ProductRequest request, CancellationToken cancellationToken = default)
        {
            if (!AreTranslationsValid(request.Translations))
                return Result<bool>.Validation(["Translation must include 'en' and 'ar' exactly once"]);

            if (!await CategoryExistsAsync(request.CategoryId, cancellationToken))
                return Result<bool>.Validation([$"category with id {request.CategoryId} does not exist"]);

            if (request.MainImage is null)
                return Result<bool>.Validation([$"Main Image is required"]);

            var ImageName = await _fileService.UploadAsync(request.MainImage, cancellationToken);
            if (ImageName is null)
                return Result<bool>.Validation([$"image must be jpg,jpeg,png or webp and less 2MB"]);

            var product = request.Adapt<Product>();
            product.MainImage = ImageName;

            try
            {
                await _unitOfWork.Products.CreateAsync(product, cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch
            {
                _fileService.Delete(ImageName);
                throw;
            }

            return Result<bool>.Success(true);
        }

        public async Task<List<ProductResponse>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            var products = await _unitOfWork.Products.GetAsync(
                includes: [p => p.Translations, products => products.Category.Translations],
                cancellationToken: cancellationToken);

            return products.Adapt<List<ProductResponse>>();
            
        }

        public async Task<Result<ProductResponse?>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var product = await _unitOfWork.Products.GetOneAsync(
                filter: p => p.Id == id,
                includes: [p => p.Translations, p => p.Category.Translations],
                cancellationToken: cancellationToken);

            if (product is null)
                return Result<ProductResponse>.NotFound(["Product not found"]);

            return Result<ProductResponse>.Success(product.Adapt<ProductResponse>());
        }

        public async Task<Result<bool>> DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            var product = await _unitOfWork.Products.GetOneAsync(
                filter: c => c.Id == id,
                cancellationToken: cancellationToken
                );

            if (product is null)
                return Result<bool>.NotFound(["product Not Found"]);

            var imageName = product.MainImage;

             _unitOfWork.Products.Remove(product);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            _fileService.Delete(imageName);

            _logger.LogInformation("Deleting product {ProductId}", id);

            return Result<bool>.Success(true);
        }

        public async Task<Result<bool>> UpdateAsync(int Id, ProductRequest request, CancellationToken cancellationToken = default)
        {
            if (!AreTranslationsValid(request.Translations))
                return Result<bool>.Validation(["Translation must include 'en' and 'ar' exactly once"]);

            if (!await CategoryExistsAsync(request.CategoryId, cancellationToken))
                return Result<bool>.Validation([$"category with id {request.CategoryId} does not exist"]);

            var product = await _unitOfWork.Products.GetOneAsync(
                filter: c => c.Id == Id,
                includes: [c => c.Translations],
                track: true,
                cancellationToken: cancellationToken
                );

            if (product is null)
                return Result<bool>.NotFound(["Product Not Found"]);

            string? oldImage = null;
            if (request.MainImage is not null)
            {
                var newImage = await _fileService.UploadAsync(request.MainImage, cancellationToken);
                if (newImage is null)
                    return Result<bool>.Validation([$"image must be jpg,jpeg,png or webp and less 2MB"]);
                oldImage = product.MainImage;

                product.MainImage = newImage;
            }

            product.Price = request.Price;
            product.Discount = request.Discount;
            product.Quantity = request.Quantity;
            product.CategoryId = request.CategoryId;

            var names = request.Translations.Select(t => t.Name.ToLower()).ToList();

            var duplicate = await _unitOfWork.Products.GetOneAsync(
                filter: c => c.Id != Id && c.Translations.Any(t => names.Contains(t.Name.ToLower())),
                cancellationToken: cancellationToken
                );

            if (duplicate is not null)
            {
                return Result<bool>.Conflict(["A product with this name elreasy exists"]);
            }

            foreach (var translation in request.Translations)
            {
                var exitingTranslation = product.Translations.FirstOrDefault(t => t.Language == translation.Language);
                exitingTranslation.Name = translation.Name;
            }

            try
            {
                 _unitOfWork.Products.Update(product);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch
            {
                // فشل الحفظ
                _fileService.Delete(product.MainImage);
                throw;
            }

            // الحفظ نجح وبدنا نحذف الصورة القديمة
            if (oldImage is not null)
            {
                _fileService.Delete(oldImage);
            }
            return Result<bool>.Success(true);
        }

        private static bool AreTranslationsValid(List<ProductTranslationRequest> translations)
        {
            var languages = translations.Select(t => t.Language).ToList();

            if (languages.Distinct().Count() != languages.Count) return false;

            return languages.Count == SupportedLanguages.Languages.Length
                && SupportedLanguages.Languages.All(lang => languages.Contains(lang));
        }
   
        private async Task<bool> CategoryExistsAsync(int id, CancellationToken cancellationToken = default)
        {
            var category = await _unitOfWork.Categories.GetOneAsync(
                filter: c => c.Id == id,
                cancellationToken: cancellationToken
                );

            return category is not null;
        }
    }
}
