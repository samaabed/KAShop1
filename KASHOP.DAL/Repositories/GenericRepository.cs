using KASHOP.DAL.Data;
using KASHOP.DAL.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;
using static System.Net.WebRequestMethods;

namespace KASHOP.DAL.Repositories
{
    public class GenericRepository<T> : IGenericRepository<T> where T : class
    {
        private readonly ApplicationDbContext _context;
        protected readonly DbSet<T> _dbSet;

        public GenericRepository(ApplicationDbContext context)
        {
            _context = context;
            _dbSet = _context.Set<T>();
            Console.WriteLine($"created repo for {_dbSet}");
        }

        public async Task CreateAsync(T entity, CancellationToken cancellationToken = default)
        {
            await _dbSet.AddAsync(entity, cancellationToken);
        }

        public void Update(T entity)
        {
            _dbSet.Update(entity);
        }

        public void Remove(T entity)
        {
            _dbSet.Remove(entity);
        }

        public async Task<List<T>> GetAsync(bool track = false, Expression<Func<T, bool>> filter = null, List<Expression<Func<T,object>>> includes = null, CancellationToken cancellationToken = default)
        {
            var query = BuildQuery(includes, track, filter);

            var entities = await query.ToListAsync(cancellationToken);
            return entities;
        }

        public async Task<T?> GetOneAsync(
            bool track = false,
            Expression<Func<T, bool>> filter = null, List<Expression<Func<T,
            object>>> includes = null,
            CancellationToken cancellationToken = default)
        {
            var query = BuildQuery(includes, track, filter);

            var entity = await query.FirstOrDefaultAsync(filter, cancellationToken);
            return entity;
        }

        private IQueryable<T> BuildQuery(List<Expression<Func<T, object>>>? includes = null, bool tracked = true, Expression<Func<T, bool>> filter = null)
        {
            IQueryable<T> query = _dbSet;

            if (!tracked)
                query = query.AsNoTracking();

            if (filter is not null)
                query = query.Where(filter);

            if (includes is not null)
            {
                foreach (var include in includes)
                {
                    query = query.Include(include);
                }
            }

            return query;
        }
    }
}
