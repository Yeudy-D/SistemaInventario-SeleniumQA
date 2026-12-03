using System.Collections.Concurrent;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

// Almacenamiento en memoria con datos iniciales
var productos = new ConcurrentDictionary<int, Producto>();
int siguienteId = 3;

productos[1] = new Producto(1, "Laptop Lenovo ThinkPad", "Tecnología", 45000m, 10);
productos[2] = new Producto(2, "Monitor Dell 24 Pulgadas", "Periféricos", 12500m, 15);
productos[3] = new Producto(3, "Teclado Mecánico RGB", "Accesorios", 3200m, 25);

const string TOKEN_VALIDO = "Bearer token-itla-2026-yeudy";

bool EsAutorizado(HttpRequest req) =>
    req.Headers.TryGetValue("Authorization", out var auth) && auth.ToString() == TOKEN_VALIDO;

// Endpoint de Login
app.MapPost("/api/login", (LoginRequest req) =>
{
    if (string.IsNullOrWhiteSpace(req.Usuario) || string.IsNullOrWhiteSpace(req.Clave))
        return Results.BadRequest(new { mensaje = "Debe completar usuario y contraseña." });

    if (req.Usuario.Length > 30 || req.Clave.Length > 30)
        return Results.BadRequest(new { mensaje = "Las credenciales exceden el límite de 30 caracteres." });

    if (req.Usuario == "admin" && req.Clave == "Admin123*")
    {
        return Results.Ok(new
        {
            token = "token-itla-2026-yeudy",
            usuario = "Administrador ITLA"
        });
    }

    return Results.Json(new { mensaje = "Usuario o contraseña incorrectos." }, statusCode: 401);
});

// Listar y Buscar (Read)
app.MapGet("/api/productos", (HttpRequest req, string? q) =>
{
    if (!EsAutorizado(req)) return Results.Unauthorized();

    var lista = productos.Values.OrderBy(p => p.Id).AsEnumerable();
    if (!string.IsNullOrWhiteSpace(q))
    {
        lista = lista.Where(p =>
            p.Nombre.Contains(q, StringComparison.OrdinalIgnoreCase) ||
            p.Categoria.Contains(q, StringComparison.OrdinalIgnoreCase));
    }
    return Results.Ok(lista);
});

// Crear (Create)
app.MapPost("/api/productos", (HttpRequest req, ProductoDto dto) =>
{
    if (!EsAutorizado(req)) return Results.Unauthorized();

    var error = ValidarProducto(dto);
    if (error != null) return Results.BadRequest(new { mensaje = error });

    int id = Interlocked.Increment(ref siguienteId);
    var nuevo = new Producto(id, dto.Nombre.Trim(), dto.Categoria.Trim(), dto.Precio, dto.Stock);
    productos[id] = nuevo;

    return Results.Created($"/api/productos/{id}", nuevo);
});

// Actualizar (Update)
app.MapPut("/api/productos/{id:int}", (HttpRequest req, int id, ProductoDto dto) =>
{
    if (!EsAutorizado(req)) return Results.Unauthorized();

    if (!productos.ContainsKey(id))
        return Results.NotFound(new { mensaje = "El producto no existe." });

    var error = ValidarProducto(dto);
    if (error != null) return Results.BadRequest(new { mensaje = error });

    var actualizado = new Producto(id, dto.Nombre.Trim(), dto.Categoria.Trim(), dto.Precio, dto.Stock);
    productos[id] = actualizado;

    return Results.Ok(actualizado);
});

// Eliminar (Delete)
app.MapDelete("/api/productos/{id:int}", (HttpRequest req, int id) =>
{
    if (!EsAutorizado(req)) return Results.Unauthorized();

    if (!productos.TryRemove(id, out _))
        return Results.NotFound(new { mensaje = "El producto no existe." });

    return Results.Ok(new { mensaje = "Producto eliminado correctamente." });
});

string? ValidarProducto(ProductoDto dto)
{
    if (string.IsNullOrWhiteSpace(dto.Nombre) || dto.Nombre.Trim().Length < 3)
        return "El nombre debe tener al menos 3 caracteres.";
    if (dto.Nombre.Trim().Length > 40)
        return "El nombre no puede superar los 40 caracteres.";
    if (string.IsNullOrWhiteSpace(dto.Categoria))
        return "Debe seleccionar una categoría.";
    if (dto.Precio <= 0 || dto.Precio > 500000)
        return "El precio debe estar entre 1 y 500,000.";
    if (dto.Stock < 0 || dto.Stock > 10000)
        return "El stock debe estar entre 0 y 10,000 unidades.";
    return null;
}

app.Run();

record LoginRequest(string Usuario, string Clave);
record ProductoDto(string Nombre, string Categoria, decimal Precio, int Stock);
record Producto(int Id, string Nombre, string Categoria, decimal Precio, int Stock);
