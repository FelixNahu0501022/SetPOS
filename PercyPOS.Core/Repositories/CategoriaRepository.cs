using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Dapper;
using PercyPOS.Core.Data;
using PercyPOS.Core.Models;

namespace PercyPOS.Core.Repositories
{
    public class CategoriaRepository
    {
        public readonly DatabaseConnection _db;

        public CategoriaRepository(DatabaseConnection db)
        {
            _db = db;
        }

        public async Task<IEnumerable<Categoria>> ObtenerPorSucursalAsync(Guid sucursalId)
        {
            using var conexion = _db.CreateConnection();
            return await conexion.QueryAsync<Categoria>(
                "SELECT * FROM categorias WHERE sucursal_id = @SucursalId AND activo = true ORDER BY nombre;",
                new { SucursalId = sucursalId });
        }

        public async Task InsertarAsync(Categoria categoria)
        {
            categoria.Id = Guid.NewGuid();
            string sql = "INSERT INTO categorias (id, nombre, sucursal_id, activo) VALUES (@Id, @Nombre, @SucursalId, true);";
            using var conexion = _db.CreateConnection();
            await conexion.ExecuteAsync(sql, categoria);
        }

        public async Task ActualizarAsync(Categoria categoria)
        {
            string sql = "UPDATE categorias SET nombre = @Nombre WHERE id = @Id;";
            using var conexion = _db.CreateConnection();
            await conexion.ExecuteAsync(sql, categoria);
        }

        public async Task EliminarAsync(Guid id)
        {
            using var conexion = _db.CreateConnection();
            
            // Validaciones de integridad estrictas
            var productosAsignados = await conexion.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM productos WHERE categoria_id = @Id;", new { Id = id });
            if (productosAsignados > 0) throw new System.InvalidOperationException("No se puede eliminar la categoría porque tiene productos registrados en su historial.");

            // Borrado lógico (Soft Delete) para no romper órdenes pasadas
            string sql = "UPDATE categorias SET activo = false WHERE id = @Id;";
            await conexion.ExecuteAsync(sql, new { Id = id });
        }
    }
}