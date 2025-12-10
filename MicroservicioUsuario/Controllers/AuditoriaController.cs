using Microsoft.AspNetCore.Mvc;
using MySql.Data.MySqlClient;
using Dapper;
using System.Text.Json;

namespace MicroservicioUsuario.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuditoriaController : ControllerBase
    {
        private readonly string _connectionString;
        private readonly ILogger<AuditoriaController> _logger;

        public AuditoriaController(IConfiguration configuration, ILogger<AuditoriaController> logger)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection") 
                ?? throw new InvalidOperationException("Connection string not found");
            _logger = logger;
        }

        /// <summary>
        /// Registra una operación en la auditoría
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> RegistrarAuditoria([FromBody] AuditoriaRequest request)
        {
            try
            {
                using var connection = new MySqlConnection(_connectionString);
                
                var query = @"
                    INSERT INTO auditoria_sistema 
                        (tabla, registro_id, operacion, id_usuario, nombre_usuario, 
                         datos_anteriores, datos_nuevos, ip_usuario, fecha)
                    VALUES 
                        (@Tabla, @RegistroId, @Operacion, @IdUsuario, @NombreUsuario,
                         @DatosAnteriores, @DatosNuevos, @IpUsuario, NOW());
                    
                    SELECT LAST_INSERT_ID() AS Id;
                ";

                var id = await connection.QuerySingleAsync<int>(query, request);

                _logger.LogInformation($"Auditoría registrada: ID {id}, Operación: {request.Operacion}, Tabla: {request.Tabla}");

                return Ok(new { success = true, id, message = "Auditoría registrada correctamente" });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error al registrar auditoría: {ex.Message}");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// Obtiene auditoría por usuario
        /// </summary>
        [HttpGet("usuario/{idUsuario}")]
        public async Task<IActionResult> ObtenerAuditoriaPorUsuario(int idUsuario, [FromQuery] int limite = 50)
        {
            try
            {
                using var connection = new MySqlConnection(_connectionString);
                
                var query = @"
                    SELECT 
                        id as Id,
                        tabla as Tabla,
                        registro_id as RegistroId,
                        operacion as Operacion,
                        id_usuario as IdUsuario,
                        nombre_usuario as NombreUsuario,
                        datos_anteriores as DatosAnteriores,
                        datos_nuevos as DatosNuevos,
                        ip_usuario as IpUsuario,
                        fecha as Fecha
                    FROM auditoria_sistema
                    WHERE id_usuario = @IdUsuario
                    ORDER BY fecha DESC
                    LIMIT @Limite;
                ";

                var registros = await connection.QueryAsync(query, new { IdUsuario = idUsuario, Limite = limite });

                return Ok(registros);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error al obtener auditoría por usuario: {ex.Message}");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// Obtiene auditoría por tabla
        /// </summary>
        [HttpGet("tabla/{tabla}")]
        public async Task<IActionResult> ObtenerAuditoriaPorTabla(string tabla, [FromQuery] int limite = 50)
        {
            try
            {
                using var connection = new MySqlConnection(_connectionString);
                
                var query = @"
                    SELECT 
                        id as Id,
                        tabla as Tabla,
                        registro_id as RegistroId,
                        operacion as Operacion,
                        id_usuario as IdUsuario,
                        nombre_usuario as NombreUsuario,
                        datos_anteriores as DatosAnteriores,
                        datos_nuevos as DatosNuevos,
                        ip_usuario as IpUsuario,
                        fecha as Fecha
                    FROM auditoria_sistema
                    WHERE tabla = @Tabla
                    ORDER BY fecha DESC
                    LIMIT @Limite;
                ";

                var registros = await connection.QueryAsync(query, new { Tabla = tabla, Limite = limite });

                return Ok(registros);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error al obtener auditoría por tabla: {ex.Message}");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// Obtiene auditoría de un registro específico
        /// </summary>
        [HttpGet("registro/{tabla}/{registroId}")]
        public async Task<IActionResult> ObtenerAuditoriaRegistro(string tabla, int registroId)
        {
            try
            {
                using var connection = new MySqlConnection(_connectionString);
                
                var query = @"
                    SELECT 
                        id as Id,
                        tabla as Tabla,
                        registro_id as RegistroId,
                        operacion as Operacion,
                        id_usuario as IdUsuario,
                        nombre_usuario as NombreUsuario,
                        datos_anteriores as DatosAnteriores,
                        datos_nuevos as DatosNuevos,
                        ip_usuario as IpUsuario,
                        fecha as Fecha
                    FROM auditoria_sistema
                    WHERE tabla = @Tabla AND registro_id = @RegistroId
                    ORDER BY fecha DESC;
                ";

                var registros = await connection.QueryAsync(query, new { Tabla = tabla, RegistroId = registroId });

                return Ok(registros);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error al obtener auditoría del registro: {ex.Message}");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// Obtiene actividad reciente (últimas 100 operaciones)
        /// </summary>
        [HttpGet("reciente")]
        public async Task<IActionResult> ObtenerActividadReciente([FromQuery] int limite = 100)
        {
            try
            {
                using var connection = new MySqlConnection(_connectionString);
                
                var query = @"
                    SELECT 
                        id as Id,
                        fecha as Fecha,
                        nombre_usuario as NombreUsuario,
                        tabla as Tabla,
                        operacion as Operacion,
                        registro_id as RegistroId
                    FROM auditoria_sistema
                    ORDER BY fecha DESC
                    LIMIT @Limite;
                ";

                var registros = await connection.QueryAsync(query, new { Limite = limite });

                return Ok(registros);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error al obtener actividad reciente: {ex.Message}");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// Obtiene resumen de auditoría por usuario
        /// </summary>
        [HttpGet("resumen/usuario")]
        public async Task<IActionResult> ObtenerResumenPorUsuario()
        {
            try
            {
                using var connection = new MySqlConnection(_connectionString);
                
                var query = @"
                    SELECT 
                        id_usuario as IdUsuario,
                        nombre_usuario as NombreUsuario,
                        tabla as Tabla,
                        operacion as Operacion,
                        COUNT(*) as TotalOperaciones,
                        MAX(fecha) as UltimaOperacion
                    FROM auditoria_sistema
                    GROUP BY id_usuario, nombre_usuario, tabla, operacion
                    ORDER BY TotalOperaciones DESC;
                ";

                var resumen = await connection.QueryAsync(query);

                return Ok(resumen);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error al obtener resumen por usuario: {ex.Message}");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// Obtiene resumen de auditoría por tabla
        /// </summary>
        [HttpGet("resumen/tabla")]
        public async Task<IActionResult> ObtenerResumenPorTabla()
        {
            try
            {
                using var connection = new MySqlConnection(_connectionString);
                
                var query = @"
                    SELECT 
                        tabla as Tabla,
                        operacion as Operacion,
                        COUNT(*) as TotalOperaciones,
                        COUNT(DISTINCT id_usuario) as UsuariosDiferentes,
                        MIN(fecha) as PrimeraOperacion,
                        MAX(fecha) as UltimaOperacion
                    FROM auditoria_sistema
                    GROUP BY tabla, operacion
                    ORDER BY TotalOperaciones DESC;
                ";

                var resumen = await connection.QueryAsync(query);

                return Ok(resumen);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error al obtener resumen por tabla: {ex.Message}");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
    }

    // DTOs
    public class AuditoriaRequest
    {
        public string Tabla { get; set; } = string.Empty;
        public int RegistroId { get; set; }
        public string Operacion { get; set; } = string.Empty;
        public int IdUsuario { get; set; }
        public string NombreUsuario { get; set; } = string.Empty;
        public string? DatosAnteriores { get; set; }
        public string? DatosNuevos { get; set; }
        public string IpUsuario { get; set; } = "N/A";
    }
}
