using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Casino.Tests;

/// <summary>Le serveur complet face à une installation abîmée.</summary>
public class PannesServeurTests
{
    [Theory]
    [InlineData("index-absent.json")]
    [InlineData("Casino.Tests.dll")] // un fichier présent, mais qui n'est pas du JSON
    public async Task Sans_index_lisible_le_casino_demarre_quand_meme(string index)
    {
        using var serveur = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("Casino:Index", Path.Combine(AppContext.BaseDirectory, index));
            b.UseSetting("Casino:Modele", "modele-absent.gguf");
        });

        using var reponse = await serveur.CreateClient().GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
    }

    [Fact]
    public async Task Une_page_inconnue_donne_404()
    {
        using var serveur = new WebApplicationFactory<Program>();

        using var reponse = await serveur.CreateClient().GetAsync("/nulle-part");

        Assert.Equal(HttpStatusCode.NotFound, reponse.StatusCode);
    }
}
