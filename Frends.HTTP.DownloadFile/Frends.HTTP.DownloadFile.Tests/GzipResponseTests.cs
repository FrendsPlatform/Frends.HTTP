using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Frends.HTTP.DownloadFile.Definitions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Frends.HTTP.DownloadFile.Tests;

[TestClass]
public class GzipResponseTests
{
    private const string Json = "{\"pl\":\"zażółć gęślą jaźń\",\"fi\":\"Hyvää yötä, älä häiritse töissä olevaa äitiä. Åke söi päärynän.\",\"ok\":true}";

    private HttpListener listener;
    private string url;
    private string filePath;
    private Task serverTask;

    // Server always gzips and sets Content-Encoding: gzip, regardless of Accept-Encoding (many real servers/proxies do).
    [TestInitialize]
    public void TestInitialize()
    {
        HTTP.ClearClientCache();
        HTTP.ClientFactory = new HttpClientFactory();
        filePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.json");

        url = $"http://localhost:{GetFreePort()}/";
        listener = new HttpListener();
        listener.Prefixes.Add(url);
        listener.Start();

        serverTask = Task.Run(async () =>
        {
            var ctx = await listener.GetContextAsync();
            using var ms = new MemoryStream();
            await using (var gz = new GZipStream(ms, CompressionLevel.Optimal, true))
            {
                var bytes = Encoding.UTF8.GetBytes(Json);
                gz.Write(bytes, 0, bytes.Length);
            }

            var payload = ms.ToArray();
            ctx.Response.StatusCode = 200;
            ctx.Response.ContentType = "application/json; charset=utf-8";
            ctx.Response.AddHeader("Content-Encoding", "gzip");
            ctx.Response.ContentLength64 = payload.Length;
            await ctx.Response.OutputStream.WriteAsync(payload);
            ctx.Response.Close();
        });
    }

    [TestCleanup]
    public void TestCleanup()
    {
        listener.Close();
        if (File.Exists(filePath)) File.Delete(filePath);
    }

    [TestMethod]
    public async Task GzipEncodedResponseShouldBeDecompressed()
    {
        var input = new Input { Url = url, FilePath = filePath };
        var options = new Options { ConnectionTimeoutSeconds = 30, DecodeResponseAutomatically = true };

        var result = await HTTP.DownloadFile(input, options, CancellationToken.None);
        await serverTask;

        Assert.IsTrue(result.Success, "Request failed");
        Assert.AreEqual(Json, await File.ReadAllTextAsync(filePath, Encoding.UTF8));
    }

    [TestMethod]
    public async Task GzipEncodedResponseShouldStayCompressedWhenDecodingDisabled()
    {
        var input = new Input { Url = url, FilePath = filePath };
        var options = new Options { ConnectionTimeoutSeconds = 30, DecodeResponseAutomatically = false };

        var result = await HTTP.DownloadFile(input, options, CancellationToken.None);
        await serverTask;

        Assert.IsTrue(result.Success, "Request failed");
        var bytes = await File.ReadAllBytesAsync(filePath);
        Assert.AreEqual(0x1F, bytes[0]);
        Assert.AreEqual(0x8B, bytes[1]);
    }

    private static int GetFreePort()
    {
        var l = new TcpListener(IPAddress.Loopback, 0);
        l.Start();
        var port = ((IPEndPoint)l.LocalEndpoint).Port;
        l.Stop();
        return port;
    }
}
