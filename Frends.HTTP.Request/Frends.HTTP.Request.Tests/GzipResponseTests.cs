using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Frends.HTTP.Request.Definitions;
using Frends.HTTP.Request.Definitions.Header;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Frends.HTTP.Request.Tests;

[TestClass]
public class GzipResponseTests
{
    private const string Json =
        "{\"pl\":\"zażółć gęślą jaźń\",\"fi\":\"Hyvää yötä, älä häiritse töissä olevaa äitiä. Åke söi päärynän.\",\"ok\":true}";

    private HttpListener listener;
    private string url;
    private Task serverTask;

    // Server always gzips and sets Content-Encoding: gzip, regardless of Accept-Encoding (many real servers/proxies do).
    [TestInitialize]
    public void TestInitialize()
    {
        HTTP.ClearClientCache();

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
    [DataRow(false)]
    [DataRow(true)]
    public async Task GzipEncodedResponseShouldBeDecompressed(bool explicitAcceptEncoding)
    {
        var headers = explicitAcceptEncoding
            ? new[]
            {
                new StandardHeader
                {
                    Name = "Accept-Encoding",
                    Value = "gzip, deflate"
                }
            }
            : Array.Empty<StandardHeader>();

        var input = new Input
        {
            Url = url,
            Headers = headers,
            ResultMethod = ReturnFormat.String,
        };

        var options = new Options
        {
            DecodeResponseAutomatically = true,
            ConnectionTimeoutSeconds = 30
        };

        var result = await HTTP.Request(input, options, CancellationToken.None);
        await serverTask;

        Assert.IsTrue(result.Success, "Request failed");
        Assert.AreEqual(Json, result.Body as string);
        Assert.IsFalse(((string)result.Body).Contains('\uFFFD'));
    }

    [TestMethod]
    public async Task GzipEncodedResponseShouldStayCompressedWhenDecodingDisabled()
    {
        var input = new Input
        {
            Url = url,
            ResultMethod = ReturnFormat.String
        };
        var options = new Options
        {
            DecodeResponseAutomatically = false,
            ConnectionTimeoutSeconds = 30
        };

        var result = await HTTP.Request(input, options, CancellationToken.None);
        await serverTask;

        Assert.AreNotEqual(Json, result.Body as string);
    }

    private static int GetFreePort()
    {
        var l = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        l.Start();
        var port = ((IPEndPoint)l.LocalEndpoint).Port;
        l.Stop();
        return port;
    }
}
