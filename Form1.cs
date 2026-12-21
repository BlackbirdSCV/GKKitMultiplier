using Microsoft.Web.WebView2.WinForms;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;
namespace GKKitMultiplier;

public partial class Form1 : Form
{
    private readonly WebView2 web = new WebView2();
    private byte[]? original;
    private bool hayCambios;
    public Form1()
    {
        InitializeComponent();
        Text = "GK Kit Multiplier";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        ClientSize = new Size(1280, 800);
        MinimumSize = new Size(900, 600);
        StartPosition = FormStartPosition.CenterScreen;
        web.Dock = DockStyle.Fill;
        Controls.Add(web);
        Load += Form1_Load;
        FormClosing += Form1_FormClosing;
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

        try
        {
        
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
                hayCambios = false;
                web.CoreWebView2.PostWebMessageAsJson("{\"type\":\"saved\"}");
            }
            else if (tipo == "ready")
            {
                EnviarArchivos();
            }

            else if (tipo == "dirty")
            {
                hayCambios = true;
            }

            else if (tipo == "import")
            {
                string nombre = Path.GetFileName(mensaje.RootElement.GetProperty("name").GetString()!);
                byte[] datos = Convert.FromBase64String(mensaje.RootElement.GetProperty("base64").GetString()!);

                string carpeta = Path.Combine(AppContext.BaseDirectory, "files");
                Directory.CreateDirectory(carpeta);
                string destino = Path.Combine(carpeta, nombre);

                if (nombre == "player.lua" && File.Exists(destino))
                {
                    return;
                }

                File.WriteAllBytes(destino, datos);
            }
        }

        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            string aviso = JsonSerializer.Serialize(new { type = "error", message = ex.Message });
            web.CoreWebView2.PostWebMessageAsJson(aviso);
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

    private void Form1_FormClosing(object? sender, FormClosingEventArgs e)
    {
        if (!hayCambios)
        {
            return;
        }

        DialogResult respuesta = MessageBox.Show(
            "Hay cambios sin guardar. ¿Cerrar de todas formas?",
            "GK Kit Multiplier",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (respuesta == DialogResult.No)
        {
            e.Cancel = true;
        }
    }
}
