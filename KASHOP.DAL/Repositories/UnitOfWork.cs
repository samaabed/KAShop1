using KASHOP.DAL.Data;
using KASHOP.DAL.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KASHOP.DAL.Repositories
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly ApplicationDbContext _context;
        private IGenericRepository<Category> _categories;
        private IGenericRepository<Product> _products;

        public UnitOfWork(ApplicationDbContext context)
        {
            _context = context;
        }

        public IGenericRepository<Category> Categories
        {
            get
            {
                if (_categories is null)
                {
                    _categories = new GenericRepository<Category>(_context);
                }
                return _categories;
            }
        }

        public IGenericRepository<Product> Products
        {
            get
            {
                if (_products is null)
                {
                    _products = new GenericRepository<Product>(_context);
                }
                return _products;
            }
        }

        public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            return await _context.SaveChangesAsync(cancellationToken);
        }
    }
}
