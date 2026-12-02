using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Frends.HTTP.SendBytes.Definitions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Frends.HTTP.SendBytes.Tests;

[TestClass]
public class GzipResponseTests
{
    private const string Json = "{\"pl\":\"zażółć gęślą jaźń\",\"fi\":\"Hyvää yötä, älä häiritse töissä olevaa äitiä. Åke söi päärynän.\",\"ok\":true}";

    private HttpListener listener;
    private string url;
    private Task serverTask;

    // Server always gzips and sets Content-Encoding: gzip, regardless of Accept-Encoding (many real servers/proxies do).
    [TestInitialize]
    public void TestInitialize()
    {
        HTTP.ClearClientCache();
        HTTP.ClientFactory = new HttpClientFactory();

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
    }

    // Without AutomaticDecompression on the HttpClientHandler the raw gzip bytes are decoded as text -> garbage with U+FFFD.
    [TestMethod]
    public async Task GzipEncodedResponseShouldBeDecompressed()
    {
        var input = new Input { Method = Definitions.Method.POST, Url = url, ContentBytes = Encoding.UTF8.GetBytes("ping") };
        var options = new Options { ConnectionTimeoutSeconds = 30, DecodeResponseAutomatically = true };

        var result = await HTTP.SendBytes(input, options, CancellationToken.None);
        await serverTask;

        Assert.IsTrue(result.Success, "Request failed");
        Assert.AreEqual(Json, result.Body);
        Assert.IsFalse(result.Body.Contains('\uFFFD'));
    }

    [TestMethod]
    public async Task GzipEncodedResponseShouldStayCompressedWhenDecodingDisabled()
    {
        var input = new Input { Method = Definitions.Method.POST, Url = url, ContentBytes = Encoding.UTF8.GetBytes("ping") };
        var options = new Options { ConnectionTimeoutSeconds = 30, DecodeResponseAutomatically = false };

        var result = await HTTP.SendBytes(input, options, CancellationToken.None);
        await serverTask;

        Assert.AreNotEqual(Json, result.Body);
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
