using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PaginaToros.Server.Context;
using PaginaToros.Server.Controllers;
using PaginaToros.Server.Repositorio.Implementacion;
using PaginaToros.Server.Services;
using PaginaToros.Server.Utilidades;
using PaginaToros.Shared.Models;
using PaginaToros.Shared.Models.Response;
using System.Security.Claims;

namespace PaginaToros.Tests;

public class Solici1ControllerSearchTests
{
    [Fact]
    public async Task SearchPaged_ByDefault_ShowsTheMostRecentRequestFirst()
    {
        using var context = CreateContext();
        Seed(context);

        var response = await SearchAsync(context, Admin());

        // Antes se ordenaba por id (3, 2, 1); la 4 no tiene establecimiento y no se lista.
        Assert.Equal(new[] { 2, 3, 1 }, response.Items.Select(x => x.Id));
        Assert.Equal(3, response.TotalCount);
    }

    [Theory]
    [InlineData(true, new[] { 3, 1, 2 })]
    [InlineData(false, new[] { 1, 3, 2 })]
    public async Task SearchPaged_ByAuthorizationDate_KeepsUnauthorizedRequestsLast(bool descending, int[] expected)
    {
        using var context = CreateContext();
        Seed(context);

        var response = await SearchAsync(context, Admin(), "Fecins", descending);

        Assert.Equal(expected, response.Items.Select(x => x.Id));
    }

    [Fact]
    public async Task SearchPaged_LimitsASocioToTheRequestsOfItsEstablishments()
    {
        using var context = CreateContext();
        Seed(context);

        var response = await SearchAsync(context, new UserSocioAccessContext
        {
            IsAuthenticated = true,
            IsSocioUser = true,
            ActiveSocioId = 1,
            ActiveSocioCode = "1000"
        });

        Assert.Equal(new[] { 3, 1 }, response.Items.Select(x => x.Id));
        Assert.Equal(2, response.TotalCount);
    }

    [Fact]
    public async Task SearchPaged_DeniesASocioWithoutActiveSocio()
    {
        using var context = CreateContext();
        Seed(context);

        var result = await CreateController(context, new UserSocioAccessContext { IsAuthenticated = true, IsSocioUser = true })
            .SearchPaged(0, 15);

        var denied = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, denied.StatusCode);
    }

    private static async Task<PagedResponse<Solici1DTO>> SearchAsync(
        hereford_prContext context,
        UserSocioAccessContext access,
        string? sortBy = null,
        bool sortDescending = true)
    {
        var result = await CreateController(context, access).SearchPaged(0, 15, null, sortBy, sortDescending);

        var ok = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status200OK, ok.StatusCode);
        return Assert.IsType<Respuesta<PagedResponse<Solici1DTO>>>(ok.Value).List;
    }

    private static UserSocioAccessContext Admin() => new()
    {
        IsAuthenticated = true,
        IsPrivilegedUser = true
    };

    private static Solici1Controller CreateController(hereford_prContext context, UserSocioAccessContext access)
    {
        var mapper = new MapperConfiguration(cfg => cfg.AddProfile<AutoMapperProfile>()).CreateMapper();

        return new Solici1Controller(
            new Solici1Repositorio(context),
            new SocioRepositorio(context),
            mapper,
            context,
            new FixedUserSocioContextService(access),
            new RecordingMailSender())
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity("TestAuth")) }
            }
        };
    }

    private static hereford_prContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<hereford_prContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        var context = new hereford_prContext(options);
        context.Database.EnsureCreated();
        return context;
    }

    private static void Seed(hereford_prContext context)
    {
        context.Estables.AddRange(
            new Estable { Id = 1, Ecod = "000001", Codsoc = "1000", Nombre = "Alfa", Fecing = string.Empty },
            new Estable { Id = 2, Ecod = "000002", Codsoc = "2000", Nombre = "Beta", Fecing = string.Empty });

        context.Solici1s.AddRange(
            new Solici1 { Id = 1, Nrosol = "000001", Codest = "000001", Fecsol = new DateTime(2024, 1, 1), Fecins = new DateTime(2024, 1, 10) },
            new Solici1 { Id = 2, Nrosol = "000002", Codest = "000002", Fecsol = new DateTime(2024, 3, 1), Fecins = null },
            new Solici1 { Id = 3, Nrosol = "000003", Codest = "000001", Fecsol = new DateTime(2024, 2, 1), Fecins = new DateTime(2024, 2, 10) },
            new Solici1 { Id = 4, Nrosol = "000004", Codest = null, Fecsol = new DateTime(2024, 4, 1) });

        context.SaveChanges();
        context.ChangeTracker.Clear();
    }

    private sealed class FixedUserSocioContextService : IUserSocioContextService
    {
        private readonly UserSocioAccessContext _context;

        public FixedUserSocioContextService(UserSocioAccessContext context)
        {
            _context = context;
        }

        public Task<UserSocioAccessContext> ResolveAsync(ClaimsPrincipal principal, CancellationToken cancellationToken = default)
            => Task.FromResult(_context);

        public Task<bool> CanAccessSocioAsync(ClaimsPrincipal principal, int socioId, CancellationToken cancellationToken = default)
            => Task.FromResult(true);
    }
}
