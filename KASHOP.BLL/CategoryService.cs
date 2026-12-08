using KASHOP.BLL.Common;
using KASHOP.BLL.Settings;
using KASHOP.DAL.DTO.Requests;
using KASHOP.DAL.DTO.Responses;
using KASHOP.DAL.Models;
using KASHOP.DAL.Repositories;
using Mapster;
using Microsoft.AspNetCore.Http.HttpResults;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KASHOP.BLL
{
    public class CategoryService : ICategoryService
    {
        private readonly IUnitOfWork _unitOfWork;

        public CategoryService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<Result<bool>> CreateAsync(CategoryRequest request, CancellationToken cancellationToken = default)
        {
            if (!AreTranslationsValid(request.Translations)) return Result<bool>.Validation(["Translations must include 'en' and 'ar' exactly once"]);

            var names = request.Translations.Select(t => t.Name.ToLower()).ToList();

            var existing = await _unitOfWork.Categories.GetOneAsync(
                filter: c => c.Translations.Any(t => names.Contains(t.Name.ToLower())),
                cancellationToken: cancellationToken
                );

            if (existing is not null) 
                return Result<bool>.Conflict(["a category with this name already exists"]);

            var category = request.Adapt<Category>();

            await _unitOfWork.Categories.CreateAsync(category, cancellationToken: cancellationToken );
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return Result<bool>.Success(true);
        }

        public async Task<Result<bool>> DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            var category = await _unitOfWork.Categories.GetOneAsync(
                filter: c => c.Id == id,
                cancellationToken: cancellationToken);

            if (category is null)
                return Result<bool>.NotFound(["Category not found"]);

            var hasProducts = await _unitOfWork.Categories.GetOneAsync(filter: c => c.Id == id && c.Products.Any());

            if (hasProducts is not null) 
                return Result<bool>.Conflict(["Category can't be deleted because it has associated products"]);

            _unitOfWork.Categories.Remove(category);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return Result<bool>.Success(true);
        }

        public async Task<List<CategoryResponse>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            var categories = await _unitOfWork.Categories.GetAsync(
                includes: [c => c.Translations],
                cancellationToken: cancellationToken);
            return categories.Adapt<List<CategoryResponse>>();
        }

        public async Task<Result<CategoryResponse?>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var category = await _unitOfWork.Categories.GetOneAsync(
                includes: [c => c.Translations],
                filter: c => c.Id == id,
                cancellationToken: cancellationToken);

            if (category is null)
                return Result<CategoryResponse>.NotFound(["Category not found"]);

            return Result<CategoryResponse>.Success(category.Adapt<CategoryResponse>());
        }

        public async Task<Result<bool>> UpdateAsync(int id, CategoryRequest request, CancellationToken cancellationToken = default)
        {
            if (!AreTranslationsValid(request.Translations))
                return Result<bool>.Validation(["Translation must include 'en' and 'ar' exactly once"]);

            var category = await _unitOfWork.Categories.GetOneAsync(
                filter: c => c.Id == id,
                includes: [c => c.Translations],
                track: true,
                cancellationToken: cancellationToken
                );

            if (category is null)
                return Result<bool>.NotFound(["Category Not Found"]);

            var names = request.Translations.Select(t => t.Name.ToLower()).ToList();

            var duplicate = await _unitOfWork.Categories.GetOneAsync(
                filter: c => c.Id != id && c.Translations.Any(t => names.Contains(t.Name.ToLower())),
                cancellationToken: cancellationToken
                );

            if (duplicate is not null)
            {
                return Result<bool>.Conflict(["A category with this name elreasy exists"]);
            }

            category.Status = request.Status;
            foreach (var translation in request.Translations)
            {
                var exitingTranslation = category.Translations.FirstOrDefault(t => t.Language == translation.Language);
                exitingTranslation.Name = translation.Name;
            }

            _unitOfWork.Categories.Update(category);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return Result<bool>.Success(true);
        }
        private static bool AreTranslationsValid(List<CategoryTranslationRequest> translations)
        {
      
            var languages = translations.Select(t => t.Language).ToList();

            if (languages.Distinct().Count() != languages.Count) return false;

            return languages.Count == SupportedLanguages.Languages.Length
                && SupportedLanguages.Languages.All(lang => languages.Contains(lang));
        }

    }

}
