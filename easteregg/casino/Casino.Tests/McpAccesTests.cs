using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Casino.Tests;

/// <summary>Le point d'accès /mcp sur le serveur complet : clé d'accès et limite de débit.</summary>
public class McpAccesTests
{
    private static WebApplicationFactory<Program> Serveur(string? cle = null) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("Casino:Modele", "modele-absent.gguf");
            b.UseSetting("CASINO_MCP_CLE", cle ?? "");
        });

    private static async Task<HttpStatusCode> Interroger(HttpClient client, string? jeton = null)
    {
        using var demande = new HttpRequestMessage(HttpMethod.Post, "/mcp")
        {
            Content = new StringContent("""{"jsonrpc":"2.0","id":1,"method":"tools/list"}""", Encoding.UTF8, "application/json"),
        };
        demande.Headers.Accept.ParseAdd("application/json");
        demande.Headers.Accept.ParseAdd("text/event-stream");
        if (jeton is not null) demande.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jeton);
        using var reponse = await client.SendAsync(demande);
        return reponse.StatusCode;
    }

    [Fact]
    public async Task Sans_cle_configuree_le_point_d_acces_repond()
    {
        using var serveur = Serveur();

        Assert.Equal(HttpStatusCode.OK, await Interroger(serveur.CreateClient()));
    }

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("mauvaise", HttpStatusCode.Unauthorized)]
    [InlineData("secret-de-test", HttpStatusCode.OK)]
    public async Task Avec_une_cle_seul_le_bon_jeton_passe(string? jeton, HttpStatusCode attendu)
    {
        using var serveur = Serveur("secret-de-test");

        Assert.Equal(attendu, await Interroger(serveur.CreateClient(), jeton));
    }

    [Fact]
    public async Task Au_dela_de_120_appels_par_minute_le_serveur_refuse()
    {
        using var serveur = Serveur();
        var client = serveur.CreateClient();

        for (var i = 0; i < 120; i++) Assert.Equal(HttpStatusCode.OK, await Interroger(client));

        Assert.Equal(HttpStatusCode.TooManyRequests, await Interroger(client));
    }
}
