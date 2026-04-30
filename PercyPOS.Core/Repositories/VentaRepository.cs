using System;
using System.Threading.Tasks;
using Dapper;
using PercyPOS.Core.Data;
using PercyPOS.Core.Models;

namespace PercyPOS.Core.Repositories
{
    public class VentaRepository
    {
        // CORRECCIÓN: Cambiado de 'internal' a 'public' para que la UI pueda acceder
        public readonly DatabaseConnection _db;

        public VentaRepository(DatabaseConnection db)
        {
            _db = db;
        }

        public async Task InsertarVentaTransaccionalAsync(Orden orden)
        {
            using var conexion = _db.CreateConnection();

            // Iniciamos la transacción SQL
            using var transaccion = conexion.BeginTransaction();

            try
            {
                // 1. Insertamos la cabecera (Orden) pasándole la transacción
                string sqlOrden = @"
                    INSERT INTO ordenes (id, turno_caja_id, sucursal_id, usuario_id, fecha, total, dinero_recibido, vuelto, estado) 
                    VALUES (@Id, @TurnoCajaId, @SucursalId, @UsuarioId, @Fecha, @Total, @DineroRecibido, @Vuelto, @Estado);";

                await conexion.ExecuteAsync(sqlOrden, orden, transaccion);

                // 2. Iteramos e insertamos cada detalle, anclados a la misma transacción
                string sqlDetalle = @"
                    INSERT INTO detalle_ordenes (id, orden_id, producto_id, cantidad, precio_unitario, subtotal) 
                    VALUES (@Id, @OrdenId, @ProductoId, @Cantidad, @PrecioUnitario, @Subtotal);";

                foreach (var detalle in orden.Detalles)
                {
                    // Generamos IDs y vinculamos a la cabecera
                    detalle.OrdenId = orden.Id;
                    if (detalle.Id == Guid.Empty) detalle.Id = Guid.NewGuid();

                    await conexion.ExecuteAsync(sqlDetalle, detalle, transaccion);
                }

                // 3. Si llega hasta aquí sin errores, guardamos todo permanentemente
                transaccion.Commit();
            }
            catch (Exception)
            {
                // Si explota en cualquier punto, revertimos todo para evitar datos corruptos
                transaccion.Rollback();
                throw;
            }
        }

        // Método para que el Administrador anule una venta errónea
        public async Task AnularOrdenAsync(Guid ordenId, string motivo, Guid adminId)
        {
            string sql = @"
                UPDATE ordenes 
                SET estado = 'Anulado', motivo_anulacion = @Motivo, anulado_por_usuario_id = @AdminId 
                WHERE id = @OrdenId;";

            using var conexion = _db.CreateConnection();
            await conexion.ExecuteAsync(sql, new { OrdenId = ordenId, Motivo = motivo, AdminId = adminId });
        }

        // Método para cerrar el turno del cajero
        public async Task CerrarTurnoCajaAsync(Guid turnoId, decimal montoDeclarado)
        {
            // Calculamos cuánto debería haber en caja (Monto Inicial + Ventas Pagadas)
            string sqlCalculo = @"
                SELECT (
                    SELECT monto_inicial FROM turnos_caja WHERE id = @TurnoId
                ) + COALESCE((
                    SELECT SUM(total) FROM ordenes WHERE turno_caja_id = @TurnoId AND estado = 'Pagado'
                ), 0);";

            string sqlCierre = @"
                UPDATE turnos_caja 
                SET estado = 'Cerrada', fecha_cierre = @FechaCierre, 
                    monto_final_sistema = @MontoSistema, monto_final_declarado = @MontoDeclarado 
                WHERE id = @TurnoId;";

            using var conexion = _db.CreateConnection();

            // 1. Obtener lo que el sistema dice que debe haber
            decimal montoSistema = await conexion.QuerySingleAsync<decimal>(sqlCalculo, new { TurnoId = turnoId });

            // 2. Cerrar el turno con ambos montos para que el Admin vea si hay descuadre
            await conexion.ExecuteAsync(sqlCierre, new
            {
                TurnoId = turnoId,
                FechaCierre = DateTime.Now,
                MontoSistema = montoSistema,
                MontoDeclarado = montoDeclarado
            });
        }

        // Método para que el Administrador vea todas las órdenes
        public async Task<System.Collections.Generic.IEnumerable<Orden>> ObtenerOrdenesGlobalesAsync()
        {
            string sql = "SELECT id, turno_caja_id AS TurnoCajaId, sucursal_id AS SucursalId, usuario_id AS UsuarioId, fecha, total, dinero_recibido AS DineroRecibido, vuelto, estado, motivo_anulacion AS MotivoAnulacion FROM ordenes ORDER BY fecha DESC;";
            using var conexion = _db.CreateConnection();
            return await conexion.QueryAsync<Orden>(sql);
        }

        public async Task<System.Collections.Generic.IEnumerable<Orden>> ObtenerOrdenesPorSucursalAsync(Guid sucursalId)
        {
            string sql = "SELECT id, turno_caja_id AS TurnoCajaId, sucursal_id AS SucursalId, usuario_id AS UsuarioId, fecha, total, dinero_recibido AS DineroRecibido, vuelto, estado, motivo_anulacion AS MotivoAnulacion FROM ordenes WHERE sucursal_id = @Id ORDER BY fecha DESC;";
            using var conexion = _db.CreateConnection();
            return await conexion.QueryAsync<Orden>(sql, new { Id = sucursalId });
        }

        // Método para que el Administrador vea los turnos de caja
        public async Task<System.Collections.Generic.IEnumerable<TurnoCaja>> ObtenerTurnosActivosAsync()
        {
            string sql = "SELECT id, sucursal_id AS SucursalId, usuario_id AS UsuarioId, fecha_apertura AS FechaApertura, monto_inicial AS MontoInicial, fecha_cierre AS FechaCierre, monto_final_sistema AS MontoFinalSistema, monto_final_declarado AS MontoFinalDeclarado, estado FROM turnos_caja ORDER BY fecha_apertura DESC;";
            using var conexion = _db.CreateConnection();
            return await conexion.QueryAsync<TurnoCaja>(sql);
        }

        public async Task<System.Collections.Generic.IEnumerable<TurnoCaja>> ObtenerTurnosPorSucursalAsync(Guid sucursalId)
        {
            string sql = "SELECT id, sucursal_id AS SucursalId, usuario_id AS UsuarioId, fecha_apertura AS FechaApertura, monto_inicial AS MontoInicial, fecha_cierre AS FechaCierre, monto_final_sistema AS MontoFinalSistema, monto_final_declarado AS MontoFinalDeclarado, estado FROM turnos_caja WHERE sucursal_id = @Id ORDER BY fecha_apertura DESC;";
            using var conexion = _db.CreateConnection();
            return await conexion.QueryAsync<TurnoCaja>(sql, new { Id = sucursalId });
        }
    }
}