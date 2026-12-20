using Microsoft.Web.WebView2.WinForms;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;
namespace GKKitMultiplier;

public partial class Form1 : Form
{
    private readonly WebView2 web = new WebView2();
    private byte[]? original;
    public Form1()
    {
        InitializeComponent();
        web.Dock = DockStyle.Fill;
        Controls.Add(web);
        Load += Form1_Load;
    }

    private async void Form1_Load(object? sender, EventArgs e)
    {
        await web.EnsureCoreWebView2Async();
        string ruta = Path.Combine(AppContext.BaseDirectory, "web", "index.html");
        web.CoreWebView2.WebMessageReceived += AlRecibirMensaje;
        web.CoreWebView2.Navigate(ruta);
    }

    private void AlRecibirMensaje(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        using JsonDocument mensaje = JsonDocument.Parse(e.WebMessageAsJson);
        string? tipo = mensaje.RootElement.GetProperty("type").GetString();

        if (tipo == "save")
        {
            string? contenido = mensaje.RootElement.GetProperty("content").GetString();

            string carpeta = Path.Combine(AppContext.BaseDirectory, "files");
            Directory.CreateDirectory(carpeta);
            string destino = Path.Combine(carpeta, "player.lua");

            if (original == null && File.Exists(destino))
            {
               original = File.ReadAllBytes(destino);
            }

            if (original != null)
            {
                File.WriteAllBytes(destino + ".bak", original);
            }

            File.WriteAllText(destino, contenido);

            web.CoreWebView2.PostWebMessageAsJson("{\"type\":\"saved\"}");
        }
        else if (tipo == "ready")
        {
            EnviarArchivos();
        }
    }

    private void EnviarArchivos()
    {
        string carpeta = Path.Combine(AppContext.BaseDirectory, "files");
        Directory.CreateDirectory(carpeta);

        var lista = new List<object>();

        foreach (string ruta in Directory.GetFiles(carpeta))
        {
            if (ruta.EndsWith(".bak"))
            {
                continue;
            }

            byte[] datos = File.ReadAllBytes(ruta);
            lista.Add(new { name = Path.GetFileName(ruta), base64 = Convert.ToBase64String(datos) });
        }

        web.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "files", files = lista }));
    }
}
