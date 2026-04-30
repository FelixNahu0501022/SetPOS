using System.Threading.Tasks;
using Dapper;
using PercyPOS.Core.Data;
using PercyPOS.Core.Models;

namespace PercyPOS.Core.Repositories
{
    public class UsuarioRepository
    {
        private readonly DatabaseConnection _db;

        public UsuarioRepository(DatabaseConnection db)
        {
            _db = db;
        }

        // Método vital para el Login
        public async Task<Usuario?> ValidarUsuarioAsync(string username, string passwordHash)
        {
            string sql = @"
                SELECT u.id, u.username, u.rol_id AS RolId, u.sucursal_id AS SucursalId, 
                       u.activo, r.nombre AS RolNombre, s.nombre AS SucursalNombre
                FROM usuarios u
                INNER JOIN roles r ON u.rol_id = r.id
                LEFT JOIN sucursales s ON u.sucursal_id = s.id
                WHERE u.username = @Username AND u.password_hash = @PasswordHash AND u.activo = true;";

            using (var conexion = _db.CreateConnection())
            {
                // Buscamos al usuario. Si no existe o la clave es mal, devolverá null.
                return await conexion.QueryFirstOrDefaultAsync<Usuario>(sql, new { Username = username, PasswordHash = passwordHash });
            }
        }

        public async Task<IEnumerable<Usuario>> ObtenerUsuariosAsync()
        {
            string sql = @"
                SELECT u.id, u.username, u.password_hash AS PasswordHash, u.rol_id AS RolId, u.sucursal_id AS SucursalId, 
                       u.activo, u.created_at AS CreatedAt, r.nombre AS RolNombre, s.nombre AS SucursalNombre
                FROM usuarios u
                INNER JOIN roles r ON u.rol_id = r.id
                LEFT JOIN sucursales s ON u.sucursal_id = s.id
                WHERE u.activo = true;";

            using (var conexion = _db.CreateConnection())
            {
                return await conexion.QueryAsync<Usuario>(sql);
            }
        }

        public async Task<bool> CrearUsuarioAsync(Usuario usuario)
        {
            string sql = @"
                INSERT INTO usuarios (id, username, password_hash, rol_id, sucursal_id, activo) 
                VALUES (@Id, @Username, @PasswordHash, @RolId, @SucursalId, @Activo);";

            using (var conexion = _db.CreateConnection())
            {
                int filasAfectadas = await conexion.ExecuteAsync(sql, usuario);
                return filasAfectadas > 0;
            }
        }

        public async Task<bool> ActualizarUsuarioAsync(Usuario usuario)
        {
            // Nota: Si el password hash viene vacío, no lo actualizamos.
            string sql = @"
                UPDATE usuarios 
                SET username = @Username, 
                    rol_id = @RolId, 
                    sucursal_id = @SucursalId, 
                    activo = @Activo
                " + (string.IsNullOrWhiteSpace(usuario.PasswordHash) ? "" : ", password_hash = @PasswordHash") + @"
                WHERE id = @Id;";

            using (var conexion = _db.CreateConnection())
            {
                int filasAfectadas = await conexion.ExecuteAsync(sql, usuario);
                return filasAfectadas > 0;
            }
        }

        public async Task<bool> EliminarUsuarioAsync(System.Guid id)
        {
            using (var conexion = _db.CreateConnection())
            {
                // Validar que no tenga turnos de caja en su historial (ni abiertos ni cerrados)
                var turnos = await conexion.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM turnos_caja WHERE usuario_id = @Id;", new { Id = id });
                if (turnos > 0) throw new System.InvalidOperationException("No se puede eliminar el usuario porque tiene turnos de caja en su historial.");

                // Validar que no tenga órdenes procesadas
                var ordenes = await conexion.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM ordenes WHERE usuario_id = @Id;", new { Id = id });
                if (ordenes > 0) throw new System.InvalidOperationException("No se puede eliminar el usuario porque tiene ventas registradas en el sistema.");

                // Borrado lógico
                string sql = "UPDATE usuarios SET activo = false WHERE id = @Id;";
                int filasAfectadas = await conexion.ExecuteAsync(sql, new { Id = id });
                return filasAfectadas > 0;
            }
        }
    }
}