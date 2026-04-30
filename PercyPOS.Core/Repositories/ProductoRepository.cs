using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Dapper;
using PercyPOS.Core.Data;
using PercyPOS.Core.Models;

namespace PercyPOS.Core.Repositories
{
    public class ProductoRepository
    {
        public readonly DatabaseConnection _db;
        public ProductoRepository(DatabaseConnection db) => _db = db;

        public async Task<IEnumerable<Producto>> ObtenerPorSucursalAsync(Guid sucursalId)
        {
            string sql = @"SELECT p.id, p.nombre, p.precio, p.categoria_id AS CategoriaId, p.sucursal_id AS SucursalId, p.activo, c.nombre AS CategoriaNombre 
                           FROM productos p INNER JOIN categorias c ON p.categoria_id = c.id 
                           WHERE p.sucursal_id = @SucursalId AND p.activo = true;";
            using var conexion = _db.CreateConnection();
            return await conexion.QueryAsync<Producto>(sql, new { SucursalId = sucursalId });
        }

        public async Task InsertarAsync(Producto producto)
        {
            string sql = "INSERT INTO productos (nombre, precio, categoria_id, sucursal_id) VALUES (@Nombre, @Precio, @CategoriaId, @SucursalId);";
            using var conexion = _db.CreateConnection();
            await conexion.ExecuteAsync(sql, producto);
        }

        public async Task ActualizarAsync(Producto producto)
        {
            string sql = "UPDATE productos SET nombre = @Nombre, precio = @Precio, categoria_id = @CategoriaId WHERE id = @Id;";
            using var conexion = _db.CreateConnection();
            await conexion.ExecuteAsync(sql, producto);
        }

        public async Task EliminarAsync(Guid id)
        {
            string sql = "UPDATE productos SET activo = false WHERE id = @Id;";
            using var conexion = _db.CreateConnection();
            await conexion.ExecuteAsync(sql, new { Id = id });
        }
    }
}