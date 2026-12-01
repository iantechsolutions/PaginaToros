using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using PaginaToros.Server.Controllers;

namespace PaginaToros.Tests;

// AccountController no tiene [Authorize] de clase: el listado de usuarios tiene que protegerse por acción.
public class AccountControllerAuthorizationTests
{
    [Theory]
    [InlineData(nameof(AccountController.SearchUsersPaged))]
    [InlineData(nameof(AccountController.GetUsers))]
    public void ListadoDeUsuarios_SoloParaAdministradores(string accion)
    {
        var metodo = typeof(AccountController).GetMethod(accion, BindingFlags.Public | BindingFlags.Instance)!;

        var authorize = metodo.GetCustomAttributes<AuthorizeAttribute>().SingleOrDefault();

        Assert.NotNull(authorize);
        Assert.Equal(new[] { "ADMINISTRADOR", "USUARIOMAESTRO" }, authorize!.Roles!.Split(',').OrderBy(x => x));
        Assert.Empty(metodo.GetCustomAttributes<AllowAnonymousAttribute>());
    }
}
