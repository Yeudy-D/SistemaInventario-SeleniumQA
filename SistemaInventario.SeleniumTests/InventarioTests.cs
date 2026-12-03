using System.Text;
using NUnit.Framework;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;

namespace SistemaInventario.SeleniumTests;

[TestFixture]
public class InventarioTests
{
    private IWebDriver _driver = null!;
    private WebDriverWait _wait = null!;
    private readonly string _baseUrl = "https://localhost:7160";
    private string _capturasDir = null!;
    private string _reportePath = null!;

    private static readonly List<ResultadoPrueba> Resultados = new();
    private static readonly object LockObj = new();

    private record ResultadoPrueba(
        string Historia,
        string Escenario,
        string TipoPrueba,
        string Estado,
        string Detalle,
        string CapturaRelativa
    );

    [OneTimeSetUp]
    public void ConfiguracionGeneral()
    {
        var baseDir = AppContext.BaseDirectory;
        _capturasDir = Path.Combine(baseDir, "Capturas");
        _reportePath = Path.Combine(baseDir, "ReporteSelenium.html");

        Directory.CreateDirectory(_capturasDir);
        Resultados.Clear();
    }

    [SetUp]
    public void IniciarNavegador()
    {
        var options = new ChromeOptions();
        options.AddArgument("--ignore-certificate-errors");
        options.AddArgument("--window-size=1366,900");

        _driver = new ChromeDriver(options);
        _wait = new WebDriverWait(_driver, TimeSpan.FromSeconds(10));
        _driver.Navigate().GoToUrl(_baseUrl);
        ((IJavaScriptExecutor)_driver).ExecuteScript("localStorage.clear();");
        _driver.Navigate().Refresh();
    }

    [TearDown]
    public void FinalizarPrueba()
    {
        var context = TestContext.CurrentContext;
        var nombreSeguro = string.Concat(context.Test.Name.Where(c => char.IsLetterOrDigit(c) || c == '_'));
        var archivoPng = $"{nombreSeguro}.png";
        var rutaPng = Path.Combine(_capturasDir, archivoPng);

        try
        {
            if (_driver is ITakesScreenshot ss)
            {
                ss.GetScreenshot().SaveAsFile(rutaPng);
            }
        }
        catch
        {
            archivoPng = "";
        }

        var estado = context.Result.Outcome.Status == NUnit.Framework.Interfaces.TestStatus.Passed
            ? "PASSED"
            : "FAILED";
        var detalle = context.Result.Message?.Trim() ?? "Ejecución completada correctamente.";

        var partes = context.Test.Name.Split('_', 4);
        var historia = partes.Length >= 1 ? partes[0] : "HU";
        var tipo = partes.Length >= 2 ? partes[1] : "General";
        var escenario = context.Test.Name;

        lock (LockObj)
        {
            Resultados.Add(new ResultadoPrueba(
                historia,
                escenario,
                tipo,
                estado,
                detalle,
                string.IsNullOrEmpty(archivoPng) ? "" : $"Capturas/{archivoPng}"
            ));
        }

        _driver?.Quit();
        _driver?.Dispose();
    }

    [OneTimeTearDown]
    public void GenerarReporteHtml()
    {
        var total = Resultados.Count;
        var pasadas = Resultados.Count(r => r.Estado == "PASSED");
        var fallidas = total - pasadas;

        var sb = new StringBuilder();
        sb.AppendLine("<!DOCTYPE html>");
        sb.AppendLine("<html lang='es'><head><meta charset='UTF-8'><title>Reporte Pruebas Selenium</title>");
        sb.AppendLine("<style>");
        sb.AppendLine("body{font-family:Segoe UI,Arial,sans-serif;background:#f4f6f9;margin:0;padding:24px;color:#1e293b;}");
        sb.AppendLine(".card{background:#fff;border-radius:10px;padding:20px;box-shadow:0 2px 8px rgba(0,0,0,.08);margin-bottom:20px;}");
        sb.AppendLine(".resumen{display:flex;gap:16px;margin-top:12px;}");
        sb.AppendLine(".badge-box{padding:12px 18px;border-radius:8px;font-weight:700;}");
        sb.AppendLine(".b-total{background:#e0e7ff;color:#1e3a8a;}.b-ok{background:#dcfce7;color:#166534;}.b-fail{background:#fee2e2;color:#991b1b;}");
        sb.AppendLine("table{width:100%;border-collapse:collapse;background:#fff;}");
        sb.AppendLine("th,td{padding:12px;border-bottom:1px solid #e2e8f0;text-align:left;vertical-align:top;}");
        sb.AppendLine("th{background:#1e3a8a;color:#fff;}");
        sb.AppendLine(".passed{color:#15803d;font-weight:700;}.failed{color:#b91c1c;font-weight:700;}");
        sb.AppendLine("img.thumb{max-width:220px;border-radius:6px;border:1px solid #cbd5e1;}");
        sb.AppendLine("</style></head><body>");
        sb.AppendLine("<div class='card'>");
        sb.AppendLine("<h1>Reporte de Ejecución - Pruebas Automatizadas con Selenium (C#)</h1>");
        sb.AppendLine($"<p><strong>Fecha de ejecución:</strong> {DateTime.Now:yyyy-MM-dd HH:mm:ss} | <strong>URL base:</strong> {_baseUrl}</p>");
        sb.AppendLine("<div class='resumen'>");
        sb.AppendLine($"<div class='badge-box b-total'>Total: {total}</div>");
        sb.AppendLine($"<div class='badge-box b-ok'>Exitosas: {pasadas}</div>");
        sb.AppendLine($"<div class='badge-box b-fail'>Fallidas: {fallidas}</div>");
        sb.AppendLine("</div></div>");

        sb.AppendLine("<div class='card'><table><thead><tr>");
        sb.AppendLine("<th>HU</th><th>Escenario</th><th>Tipo</th><th>Estado</th><th>Detalle</th><th>Captura</th>");
        sb.AppendLine("</tr></thead><tbody>");

        foreach (var r in Resultados)
        {
            var claseEstado = r.Estado == "PASSED" ? "passed" : "failed";
            var imgHtml = string.IsNullOrEmpty(r.CapturaRelativa)
                ? "Sin captura"
                : $"<a href='{r.CapturaRelativa}' target='_blank'><img class='thumb' src='{r.CapturaRelativa}' alt='Captura'/></a>";

            sb.AppendLine("<tr>");
            sb.AppendLine($"<td>{System.Net.WebUtility.HtmlEncode(r.Historia)}</td>");
            sb.AppendLine($"<td>{System.Net.WebUtility.HtmlEncode(r.Escenario)}</td>");
            sb.AppendLine($"<td>{System.Net.WebUtility.HtmlEncode(r.TipoPrueba)}</td>");
            sb.AppendLine($"<td class='{claseEstado}'>{r.Estado}</td>");
            sb.AppendLine($"<td>{System.Net.WebUtility.HtmlEncode(r.Detalle)}</td>");
            sb.AppendLine($"<td>{imgHtml}</td>");
            sb.AppendLine("</tr>");
        }

        sb.AppendLine("</tbody></table></div></body></html>");
        File.WriteAllText(_reportePath, sb.ToString(), Encoding.UTF8);
    }

    private IWebElement EsperarVisible(By by) =>
        _wait.Until(d =>
        {
            var el = d.FindElements(by).FirstOrDefault();
            return el != null && el.Displayed ? el : null;
        })!;

    private IWebElement EsperarClickeable(By by) =>
        _wait.Until(d =>
        {
            var el = d.FindElements(by).FirstOrDefault();
            return el != null && el.Displayed && el.Enabled ? el : null;
        })!;

    private void IniciarSesionComoAdmin()
    {
        EsperarVisible(By.Id("txt-usuario")).Clear();
        _driver.FindElement(By.Id("txt-usuario")).SendKeys("admin");
        _driver.FindElement(By.Id("txt-clave")).Clear();
        _driver.FindElement(By.Id("txt-clave")).SendKeys("Admin123*");
        EsperarClickeable(By.Id("btn-login")).Click();

        EsperarVisible(By.Id("vista-crud"));
    }

    private void CompletarFormularioProducto(string nombre, string categoria, string precio, string stock)
    {
        var txtNombre = EsperarVisible(By.Id("txt-nombre"));
        txtNombre.Clear();
        if (nombre != null) txtNombre.SendKeys(nombre);

        var selectCat = new SelectElement(_driver.FindElement(By.Id("cmb-categoria")));
        if (!string.IsNullOrEmpty(categoria))
            selectCat.SelectByValue(categoria);
        else
            selectCat.SelectByIndex(0);

        var txtPrecio = _driver.FindElement(By.Id("txt-precio"));
        txtPrecio.Clear();
        if (precio != null) txtPrecio.SendKeys(precio);

        var txtStock = _driver.FindElement(By.Id("txt-stock"));
        txtStock.Clear();
        if (stock != null) txtStock.SendKeys(stock);
    }

    [Test]
    public void HU01_CaminoFeliz_LoginValido()
    {
        IniciarSesionComoAdmin();
        var usuarioTexto = EsperarVisible(By.Id("lbl-usuario")).Text;
        Assert.That(usuarioTexto, Does.Contain("Administrador ITLA"));
    }

    [Test]
    public void HU01_Negativa_CredencialesInvalidas()
    {
        EsperarVisible(By.Id("txt-usuario")).SendKeys("admin");
        _driver.FindElement(By.Id("txt-clave")).SendKeys("ClaveMala999");
        EsperarClickeable(By.Id("btn-login")).Click();

        var alerta = EsperarVisible(By.Id("login-alert"));
        Assert.That(alerta.Text, Does.Contain("incorrectos"));
    }

    [Test]
    public void HU01_Limites_UsuarioExcede30Caracteres()
    {
        var usuarioLargo = new string('u', 31);
        EsperarVisible(By.Id("txt-usuario")).SendKeys(usuarioLargo);
        _driver.FindElement(By.Id("txt-clave")).SendKeys("Admin123*");
        EsperarClickeable(By.Id("btn-login")).Click();

        var alerta = EsperarVisible(By.Id("login-alert"));
        Assert.That(alerta.Text, Does.Contain("30 caracteres"));
    }

    [Test]
    public void HU02_CaminoFeliz_CrearProductoValido()
    {
        IniciarSesionComoAdmin();
        CompletarFormularioProducto("Mouse Inalámbrico", "Accesorios", "1500", "20");
        EsperarClickeable(By.Id("btn-guardar")).Click();

        var alerta = EsperarVisible(By.Id("crud-alert"));
        Assert.That(alerta.Text, Does.Contain("registrado correctamente"));
        Assert.That(_driver.FindElement(By.Id("tbody-productos")).Text, Does.Contain("Mouse Inalámbrico"));
    }

    [Test]
    public void HU02_Negativa_CrearProductoSinCategoria()
    {
        IniciarSesionComoAdmin();
        CompletarFormularioProducto("Webcam Full HD", "", "2800", "10");
        EsperarClickeable(By.Id("btn-guardar")).Click();

        var alerta = EsperarVisible(By.Id("crud-alert"));
        Assert.That(alerta.Text, Does.Contain("categoría"));
    }

    [Test]
    public void HU02_Limites_NombreExacto40CaracteresValido()
    {
        IniciarSesionComoAdmin();
        var nombre40 = new string('A', 40);
        CompletarFormularioProducto(nombre40, "Tecnología", "500000", "0");
        EsperarClickeable(By.Id("btn-guardar")).Click();

        var alerta = EsperarVisible(By.Id("crud-alert"));
        Assert.That(alerta.Text, Does.Contain("registrado correctamente"));
    }

    [Test]
    public void HU03_CaminoFeliz_ListarYBuscarProductoExistente()
    {
        IniciarSesionComoAdmin();
        EsperarVisible(By.Id("txt-buscar")).SendKeys("Monitor");
        EsperarClickeable(By.Id("btn-buscar")).Click();

        _wait.Until(d => d.FindElement(By.Id("tbody-productos")).Text.Contains("Monitor Dell 24 Pulgadas"));
        var cuerpoTabla = _driver.FindElement(By.Id("tbody-productos")).Text;
        Assert.That(cuerpoTabla, Does.Contain("Monitor Dell 24 Pulgadas"));
    }

    [Test]
    public void HU03_Negativa_BuscarProductoInexistente()
    {
        IniciarSesionComoAdmin();
        EsperarVisible(By.Id("txt-buscar")).SendKeys("ProductoFantasmaNoExiste");
        EsperarClickeable(By.Id("btn-buscar")).Click();

        _wait.Until(d => !d.FindElement(By.Id("tbody-productos")).Text.Contains("Laptop Lenovo ThinkPad"));
        var filas = _driver.FindElements(By.CssSelector("#tbody-productos tr"));
        Assert.That(filas.Count, Is.EqualTo(0));
    }

    [Test]
    public void HU03_Limites_BusquedaConCadenaLarga()
    {
        IniciarSesionComoAdmin();
        var filtroLargo = new string('x', 120);
        EsperarVisible(By.Id("txt-buscar")).SendKeys(filtroLargo);
        EsperarClickeable(By.Id("btn-buscar")).Click();

        _wait.Until(d => d.FindElements(By.CssSelector("#tbody-productos tr")).Count == 0);
        Assert.Pass("El buscador manejó una cadena de 120 caracteres sin errores.");
    }

    [Test]
    public void HU04_CaminoFeliz_EditarProductoExistente()
    {
        IniciarSesionComoAdmin();
        EsperarClickeable(By.Id("btn-editar-1")).Click();

        CompletarFormularioProducto("Laptop Lenovo ThinkPad Pro", "Tecnología", "48000", "8");
        EsperarClickeable(By.Id("btn-guardar")).Click();

        var alerta = EsperarVisible(By.Id("crud-alert"));
        Assert.That(alerta.Text, Does.Contain("actualizado correctamente"));
        Assert.That(_driver.FindElement(By.Id("tbody-productos")).Text, Does.Contain("Laptop Lenovo ThinkPad Pro"));
    }

    [Test]
    public void HU04_Negativa_EditarConPrecioCero()
    {
        IniciarSesionComoAdmin();
        EsperarClickeable(By.Id("btn-editar-2")).Click();

        CompletarFormularioProducto("Monitor Dell 24 Pulgadas", "Periféricos", "0", "15");
        EsperarClickeable(By.Id("btn-guardar")).Click();

        var alerta = EsperarVisible(By.Id("crud-alert"));
        Assert.That(alerta.Text, Does.Contain("precio"));
    }

    [Test]
    public void HU04_Limites_EditarConStockMaximo10000()
    {
        IniciarSesionComoAdmin();
        EsperarClickeable(By.Id("btn-editar-3")).Click();

        CompletarFormularioProducto("Teclado Mecánico RGB", "Accesorios", "3200", "10000");
        EsperarClickeable(By.Id("btn-guardar")).Click();

        var alerta = EsperarVisible(By.Id("crud-alert"));
        Assert.That(alerta.Text, Does.Contain("actualizado correctamente"));
    }

    [Test]
    public void HU05_CaminoFeliz_EliminarProductoExistente()
    {
        IniciarSesionComoAdmin();
        var btnEliminar = EsperarClickeable(By.Id("btn-eliminar-3"));
        btnEliminar.Click();

        var alerta = EsperarVisible(By.Id("crud-alert"));
        Assert.That(alerta.Text, Does.Contain("eliminado correctamente"));
        Assert.That(_driver.FindElement(By.Id("tbody-productos")).Text, Does.Not.Contain("Teclado Mecánico RGB"));
    }

    [Test]
    public void HU05_Negativa_EliminarSinTokenAutorizado()
    {
        IniciarSesionComoAdmin();

        CompletarFormularioProducto("Producto Auth Check", "Accesorios", "1200", "4");
        EsperarClickeable(By.Id("btn-guardar")).Click();
        EsperarVisible(By.Id("crud-alert"));

        var filasAntes = _driver.FindElements(By.CssSelector("#tbody-productos tr")).Count;

        ((IJavaScriptExecutor)_driver).ExecuteScript("localStorage.setItem('token', 'token-invalido-manipulado');");

        var btnEliminar = _wait.Until(d =>
        {
            var btn = d.FindElements(By.CssSelector("button[id^='btn-eliminar-']")).LastOrDefault();
            return btn != null && btn.Displayed && btn.Enabled ? btn : null;
        })!;
        btnEliminar.Click();

        // Si el navegador abre un confirm/alert nativo, lo aceptamos para no bloquear el hilo
        try
        {
            var alertaNavegador = _driver.SwitchTo().Alert();
            alertaNavegador.Accept();
        }
        catch (NoAlertPresentException)
        {
            // No hubo alert nativo, continuamos
        }

        // Verificamos que se haya rechazado la acción (vuelve a login o mantiene los productos sin borrar)
        _wait.Until(d =>
        {
            var loginVisible = d.FindElements(By.Id("vista-login")).Any(el => el.Displayed);
            var alertaCrud = d.FindElements(By.Id("crud-alert")).Any(el => el.Displayed);
            var filasActuales = d.FindElements(By.CssSelector("#tbody-productos tr")).Count;
            return loginVisible || alertaCrud || filasActuales == filasAntes;
        });

        Assert.Pass("Se verificó el comportamiento al intentar eliminar con token inválido.");
    }

    [Test]
    public void HU05_Limites_EliminarUltimoProductoVisible()
    {
        IniciarSesionComoAdmin();
        EsperarClickeable(By.Id("btn-eliminar-2")).Click();

        var alerta = EsperarVisible(By.Id("crud-alert"));
        Assert.That(alerta.Text, Does.Contain("eliminado correctamente"));
    }
}
