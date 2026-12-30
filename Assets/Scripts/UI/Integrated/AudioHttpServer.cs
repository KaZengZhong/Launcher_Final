using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Threading;
using UnityEngine;

/// <summary>
/// Servidor HTTP embebido que sirve archivos de audio locales como URLs accesibles en LAN.
/// Permite que clientes remotos descarguen el audio del examinador sin copiar archivos.
/// REQUISITO WINDOWS: HttpListener necesita permisos de administrador para escuchar en
/// interfaces de red (IP != localhost). Ejecutar el Launcher como administrador, o
/// registrar previamente la URL con:
///   netsh http add urlacl url=http://*:8765/ user=Everyone
/// </summary>
public static class AudioHttpServer
{
    private static HttpListener              _listener;
    private static Thread                    _thread;
    private static Dictionary<string, string> _urlToPath = new Dictionary<string, string>();

    public const int DefaultPort = 8765;

    // Propiedad para verificar si el servidor está corriendo
    public static bool IsRunning => _listener != null && _listener.IsListening;

    
    public static List<string> Start(List<string> localPaths, string hostIp, int port = DefaultPort)
    {
        Stop(); // Limpiar instancia anterior

        _urlToPath.Clear();
        var urls = new List<string>();

        foreach (string path in localPaths)
        {
            // Generar clave única basada en el nombre de archivo
            string filename = Path.GetFileName(path);
            string key      = filename;
            int    suffix   = 1;
            while (_urlToPath.ContainsKey(key))
            {
                key = $"{Path.GetFileNameWithoutExtension(filename)}_{suffix++}{Path.GetExtension(filename)}";
            }

            _urlToPath[key] = path;
            string url = $"http://{hostIp}:{port}/{Uri.EscapeDataString(key)}";
            urls.Add(url);
        }

        // Crear listener
        _listener = new HttpListener();

        // Para pruebas en la misma PC (127.0.0.1), el prefijo de abajo NO requiere admin.
        bool isLocalhost = hostIp == "127.0.0.1" || hostIp.ToLower() == "localhost";
        string prefix = isLocalhost
            ? $"http://127.0.0.1:{port}/"
            : $"http://*:{port}/";   // LAN: requiere admin o netsh
        _listener.Prefixes.Add(prefix);

        try
        {
            _listener.Start();
            _thread = new Thread(ListenLoop) { IsBackground = true, Name = "AudioHttpServer" };
            _thread.Start();
            Debug.Log($"[AudioHttpServer] Servidor iniciado en {prefix}. " +
                      $"{_urlToPath.Count} archivos disponibles.");
        }
        catch (HttpListenerException ex) when (ex.ErrorCode == 5) // ERROR_ACCESS_DENIED
        {
            Debug.LogError("[AudioHttpServer] Acceso denegado al abrir puerto de red.\n" +
                           "Para LAN: ejecuta el Launcher como Administrador, o registra la URL:\n" +
                           $"  netsh http add urlacl url=http://*:{port}/ user=Everyone");
            _listener = null;
            // Fallback: devolver rutas locales originales
            // (clientes en la misma PC pueden leerlas via file:///)
            return new List<string>(localPaths);
        }
        catch (Exception e)
        {
            Debug.LogError($"[AudioHttpServer] Error al iniciar: {e.Message}");
            _listener = null;
            return new List<string>(localPaths);
        }

        return urls;
    }

    // Detener el servidor y limpiar recursos
    public static void Stop()
    {
        if (_listener != null)
        {
            try { _listener.Stop(); }
            catch { /* ignorar errores al detener */ }
            _listener = null;
        }

        if (_thread != null)
        {
            _thread.Join(500);
            _thread = null;
        }

        _urlToPath.Clear();
        Debug.Log("[AudioHttpServer] Servidor detenido.");
    }

    // Loop principal del servidor HTTP, ejecutado en un hilo separado
    private static void ListenLoop()
    {
        while (_listener != null && _listener.IsListening)
        {
            HttpListenerContext ctx = null;
            try
            {
                ctx = _listener.GetContext();           // bloqueante
            }
            catch (HttpListenerException)
            {
                break;                                  // servidor detenido normalmente
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[AudioHttpServer] Error en GetContext: {e.Message}");
                continue;
            }

            // Manejar la petición en el ThreadPool para no bloquear el loop
            ThreadPool.QueueUserWorkItem(_ => HandleRequest(ctx));
        }
    }

    private static void HandleRequest(HttpListenerContext ctx)
    {
        try
        {
            string rawPath  = ctx.Request.Url.LocalPath.TrimStart('/');
            string filename = Uri.UnescapeDataString(rawPath);

            if (_urlToPath.TryGetValue(filename, out string filePath) && File.Exists(filePath))
            {
                byte[] bytes = File.ReadAllBytes(filePath);
                ctx.Response.StatusCode      = 200;
                ctx.Response.ContentType     = GetMimeType(filePath);
                ctx.Response.ContentLength64 = bytes.Length;
                ctx.Response.OutputStream.Write(bytes, 0, bytes.Length);
                Debug.Log($"[AudioHttpServer] Sirviendo '{filename}' ({bytes.Length} bytes).");
            }
            else
            {
                ctx.Response.StatusCode = 404;
                Debug.LogWarning($"[AudioHttpServer] Archivo no encontrado: '{filename}'.");
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[AudioHttpServer] Error manejando petición: {e.Message}");
        }
        finally
        {
            try { ctx.Response.OutputStream.Close(); } catch { }
        }
    }

    // Get MIME type based on file extension
    private static string GetMimeType(string path)
    {
        switch (Path.GetExtension(path).ToLowerInvariant())
        {
            case ".mp3":  return "audio/mpeg";
            case ".wav":  return "audio/wav";
            case ".ogg":  return "audio/ogg";
            case ".aiff":
            case ".aif":  return "audio/aiff";
            case ".jpg":
            case ".jpeg": return "image/jpeg";
            case ".png":  return "image/png";
            case ".gif":  return "image/gif";
            case ".webp": return "image/webp";
            case ".mp4":  return "video/mp4";
            case ".webm": return "video/webm";
            case ".mov":  return "video/quicktime";
            default:      return "application/octet-stream";
        }
    }
}
