using Dapper;
using MicroservicioUsuario.Domain.Entities;
using MicroservicioUsuario.Domain.Interfaces;

public class UsuarioRepository : IRepository<Usuario>
{
    private readonly MySqlConnectionSingleton _connection;

    public UsuarioRepository(MySqlConnectionSingleton connection)
    {
        _connection = connection;
    }

    // ============================================================
    // LISTAR SOLO ACTIVOS
    // ============================================================
    public IEnumerable<Usuario> Listar()
    {
        using var conn = _connection.CreateConnection();
        return conn.Query<Usuario>(@"
            SELECT 
                id_usuario AS Id_Usuario,
                nombres AS Nombres,
                primer_apellido AS PrimerApellido,
                segundo_apellido AS SegundoApellido,
                nombre_usuario AS NombreUsuario,
                contraseña AS Contraseña,
                email AS Email,
                rol AS Rol,
                estado AS Estado,
                disponible_tarea AS DisponibleTarea,
                requiere_cambio_contraseña AS RequiereCambioContraseña,
                fechaRegistro AS FechaRegistro,
                ultimaModificacion AS UltimaModificacion
            FROM Usuario
            WHERE estado = 1;
        ");
    }

    // ============================================================
    // OBTENER POR ID
    // ============================================================
    public Usuario? Obtener(int id)
    {
        using var conn = _connection.CreateConnection();
        return conn.QueryFirstOrDefault<Usuario>(@"
            SELECT 
                id_usuario AS Id_Usuario,
                nombres AS Nombres,
                primer_apellido AS PrimerApellido,
                segundo_apellido AS SegundoApellido,
                nombre_usuario AS NombreUsuario,
                email AS Email,
                contraseña AS Contraseña,
                rol AS Rol,
                estado AS Estado,
                disponible_tarea AS DisponibleTarea,
                requiere_cambio_contraseña AS RequiereCambioContraseña,
                fechaRegistro AS FechaRegistro,
                ultimaModificacion AS UltimaModificacion
            FROM Usuario
            WHERE id_usuario = @id;
        ", new { id });
    }

    // ============================================================
    // CREAR
    // ============================================================
    public void Crear(Usuario u)
    {
        using var conn = _connection.CreateConnection();
        conn.Execute(@"
            INSERT INTO Usuario 
                (nombres, primer_apellido, segundo_apellido, nombre_usuario, 
                 email, contraseña, rol, estado, disponible_tarea, requiere_cambio_contraseña,
                 fechaRegistro, ultimaModificacion)
            VALUES 
                (@Nombres, @PrimerApellido, @SegundoApellido, @NombreUsuario, 
                 @Email, @Contraseña, @Rol, @Estado, @DisponibleTarea, @RequiereCambioContraseña,
                 NOW(), NOW());
        ", u);
    }

    // ============================================================
    // EDITAR
    // ============================================================
    public void Editar(Usuario u)
    {
        using var conn = _connection.CreateConnection();
        conn.Execute(@"
            UPDATE Usuario SET
                nombres = @Nombres,
                primer_apellido = @PrimerApellido,
                segundo_apellido = @SegundoApellido,
                nombre_usuario = @NombreUsuario,
                email = @Email,
                contraseña = @Contraseña,
                rol = @Rol,
                estado = @Estado,
                disponible_tarea = @DisponibleTarea,
                requiere_cambio_contraseña = @RequiereCambioContraseña,
                ultimaModificacion = NOW()
            WHERE id_usuario = @Id_Usuario;
        ", u);
    }

    // ============================================================
    // ELIMINAR LÓGICO (estado = 0)
    // ============================================================
    public void Eliminar(int id)
    {
        using var conn = _connection.CreateConnection();
        conn.Execute(@"
            UPDATE Usuario
            SET 
                estado = 0,
                ultimaModificacion = NOW()
            WHERE id_usuario = @id;
        ", new { id });
    }

    // ============================================================
    // MÉTODOS PARA GESTIÓN DE DISPONIBILIDAD DE TAREAS
    // ============================================================

    public void MarcarEmpleadoOcupado(int idUsuario)
    {
        using var conn = _connection.CreateConnection();
        conn.Execute(@"
            UPDATE Usuario
            SET 
                disponible_tarea = 0,
                ultimaModificacion = NOW()
            WHERE id_usuario = @idUsuario
              AND rol = 'Empleado'
              AND estado = 1;
        ", new { idUsuario });
    }

    public void MarcarEmpleadoDisponible(int idUsuario)
    {
        using var conn = _connection.CreateConnection();
        conn.Execute(@"
            UPDATE Usuario
            SET 
                disponible_tarea = 1,
                ultimaModificacion = NOW()
            WHERE id_usuario = @idUsuario
              AND rol = 'Empleado'
              AND estado = 1;
        ", new { idUsuario });
    }

    public bool VerificarEmpleadoDisponible(int idUsuario)
    {
        using var conn = _connection.CreateConnection();
        var result = conn.QueryFirstOrDefault<dynamic>(@"
            SELECT rol, estado, disponible_tarea AS DisponibleTarea
            FROM Usuario
            WHERE id_usuario = @idUsuario;
        ", new { idUsuario });

        if (result == null)
            return false;

        // Si no es empleado, no tiene restricción
        if (result.rol != "Empleado")
            return true;

        // Si es empleado, verificar estado y disponibilidad
        return result.estado == 1 && result.DisponibleTarea == 1;
    }

    public IEnumerable<Usuario> ObtenerEmpleadosDisponibles()
    {
        using var conn = _connection.CreateConnection();
        return conn.Query<Usuario>(@"
            SELECT 
                id_usuario AS Id_Usuario,
                nombres AS Nombres,
                primer_apellido AS PrimerApellido,
                segundo_apellido AS SegundoApellido,
                nombre_usuario AS NombreUsuario,
                email AS Email,
                rol AS Rol,
                estado AS Estado,
                disponible_tarea AS DisponibleTarea,
                fechaRegistro AS FechaRegistro
            FROM Usuario
            WHERE rol = 'Empleado'
              AND estado = 1
              AND disponible_tarea = 1
            ORDER BY nombre_usuario;
        ");
    }
}
