using AutoMapper;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;
using PaginaToros.Server.Context;
using PaginaToros.Server.Controllers;
using PaginaToros.Server.Repositorio.Implementacion;
using PaginaToros.Server.Services;
using PaginaToros.Server.Utilidades;
using PaginaToros.Shared.Models;
using PaginaToros.Shared.Models.Response;
using System.Security.Claims;

namespace PaginaToros.Tests;

public class TransanControllerTests
{
    [Fact]
    public async Task Guardar_SetsProcessDateOnCreate()
    {
        using var scope = CreateContext();
        Seed(scope.Context);

        var controller = CreateController(scope.Context);
        var request = BuildCreateRequest();

        var result = await controller.Guardar(request);

        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);
        var response = Assert.IsType<Respuesta<TransanDTO>>(okResult.Value);

        Assert.Equal(1, response.Exito);
        Assert.NotNull(response.List);
        Assert.True(response.List!.FchUsu.HasValue);

        var persisted = await scope.Context.Transans.FirstAsync();
        Assert.True(persisted.FchUsu.HasValue);
    }

    [Fact]
    public async Task Guardar_QueuesNotificationCopiedToConfiguredPlantelesAddress()
    {
        using var scope = CreateContext();
        Seed(scope.Context);

        var controller = CreateController(scope.Context);

        var result = await controller.Guardar(BuildCreateRequest());

        Assert.IsType<OkObjectResult>(result);
        var outbox = await scope.Context.TransanMailOutboxes.SingleAsync();
        Assert.Equal("Pendiente", outbox.Estado);
        Assert.Contains(RecordingMailSender.TestPlantelesAddress, outbox.Destinatarios.Split(';'));
    }

    [Fact]
    public async Task Editar_KeepsOriginalProcessDate()
    {
        using var scope = CreateContext();
        Seed(scope.Context);

        var controller = CreateController(scope.Context);

        var createResult = await controller.Guardar(BuildCreateRequest());
        var createOk = Assert.IsType<OkObjectResult>(createResult);
        Assert.Equal(StatusCodes.Status200OK, createOk.StatusCode);
        var createResponse = Assert.IsType<Respuesta<TransanDTO>>(createOk.Value);
        Assert.NotNull(createResponse.List);

        var original = createResponse.List!;
        Assert.True(original.FchUsu.HasValue);
        var originalDate = original.FchUsu.Value;

        var editRequest = BuildEditRequest(original.Id, originalDate.AddDays(5));
        var editResult = await controller.Editar(editRequest);

        var editOk = Assert.IsType<OkObjectResult>(editResult);
        Assert.Equal(StatusCodes.Status200OK, editOk.StatusCode);
        var editResponse = Assert.IsType<Respuesta<TransanDTO>>(editOk.Value);

        Assert.Equal(1, editResponse.Exito);

        var persisted = await scope.Context.Transans.FirstAsync(x => x.Id == original.Id);
        Assert.Equal(originalDate, persisted.FchUsu);
    }

    [Fact]
    public async Task Eliminar_RevertsStock_AndDeletesTransfer()
    {
        using var scope = CreateContext();
        Seed(scope.Context);

        var controller = CreateController(scope.Context);
        var createResult = await controller.Guardar(BuildCreateRequest());
        var createOk = Assert.IsType<OkObjectResult>(createResult);
        var createResponse = Assert.IsType<Respuesta<TransanDTO>>(createOk.Value);
        Assert.NotNull(createResponse.List);

        var created = createResponse.List!;
        var deleteResult = await controller.Eliminar(created.Id);
        var deleteOk = Assert.IsType<ObjectResult>(deleteResult);
        Assert.Equal(StatusCodes.Status200OK, deleteOk.StatusCode);
        var deleteResponse = Assert.IsType<Respuesta<string>>(deleteOk.Value);
        Assert.Equal(1, deleteResponse.Exito);

        var seller = await scope.Context.Planteles.FirstAsync(x => x.Id == 1);
        var buyer = await scope.Context.Planteles.FirstAsync(x => x.Id == 2);

        Assert.Equal(10, seller.Varede);
        Assert.Equal(5, buyer.Varede);
        Assert.False(await scope.Context.Transans.AnyAsync(x => x.Id == created.Id));
    }

    [Fact]
    public async Task Guardar_SinPlantelDestino_SoloDescuentaOrigen_YEliminarLoRevierte()
    {
        using var scope = CreateContext();
        Seed(scope.Context);

        // Comprador que no es socio: sin socio comprador ni plantel destino.
        var request = BuildCreateRequest();
        request.Transan!.Scom = null;
        request.Transan.Cnom = null;
        request.Transan.NvoPla = null;
        request.Transan.PlantDestinoId = null;
        request.CompradorId = null;
        request.MailComprador = null;
        request.PlantDestinoId = null;

        var controller = CreateController(scope.Context);
        var createResult = await controller.Guardar(request);
        var createOk = Assert.IsType<OkObjectResult>(createResult);
        var created = Assert.IsType<Respuesta<TransanDTO>>(createOk.Value).List!;

        Assert.Null(created.NvoPla);
        Assert.Null(created.PlantDestinoId);
        Assert.Equal(8, (await scope.Context.Planteles.FirstAsync(x => x.Id == 1)).Varede);
        Assert.Equal(5, (await scope.Context.Planteles.FirstAsync(x => x.Id == 2)).Varede);

        var audit = await scope.Context.TransanTransferAudits.FirstAsync(x => x.TransanId == created.Id);
        Assert.Equal(10, audit.OrigenAntes);
        Assert.Equal(8, audit.OrigenDespues);
        Assert.Null(audit.DestinoAntes);
        Assert.Null(audit.DestinoDespues);

        var deleteResult = await controller.Eliminar(created.Id);
        var deleteOk = Assert.IsType<ObjectResult>(deleteResult);
        Assert.Equal(StatusCodes.Status200OK, deleteOk.StatusCode);
        Assert.Equal(10, (await scope.Context.Planteles.FirstAsync(x => x.Id == 1)).Varede);
        Assert.Equal(5, (await scope.Context.Planteles.FirstAsync(x => x.Id == 2)).Varede);
    }

    [Fact]
    public async Task Guardar_AcceptsRealWorldPlantelCodesAndVipHacienda()
    {
        // Regresion: PLANT/NVO_PLA eran varchar(4) y TIPHAC varchar(4), pero
        // PLANTEL.PLACOD es varchar(10) y 'PHVIP' ocupa 5. Codigos como 5R141 /
        // 5RB52 hacian fallar el guardado con "Data too long for column".
        using var scope = CreateContext();
        Seed(scope.Context);

        scope.Context.Planteles.AddRange(
            new Plantel
            {
                Id = 10,
                Placod = "5R141",
                Anioex = "2025",
                Nrocri = "1000",
                Estado = "A",
                Fecing = "2025/01/01",
                Vqcsrp = 239
            },
            new Plantel
            {
                Id = 11,
                Placod = "5RB52",
                Anioex = "2025",
                Nrocri = "2000",
                Estado = "A",
                Fecing = "2025/01/01",
                Vqcsrp = 101
            });
        scope.Context.SaveChanges();
        scope.Context.ChangeTracker.Clear();

        var controller = CreateController(scope.Context);
        var request = BuildCreateRequest();
        request.Transan.Plant = "5R141";
        request.Transan.NvoPla = "5RB52";
        request.Transan.PlantOrigenId = 10;
        request.Transan.PlantDestinoId = 11;
        request.PlantOrigenId = 10;
        request.PlantDestinoId = 11;
        request.Transan.Tiphac = "PHVIP";
        request.Transan.Tipohem = "VQ";
        request.Transan.Hemsta = "PR";
        request.Transan.CantHem = 17;

        var result = await controller.Guardar(request);

        var okResult = Assert.IsType<OkObjectResult>(result);
        var response = Assert.IsType<Respuesta<TransanDTO>>(okResult.Value);
        Assert.Equal(1, response.Exito);

        var seller = await scope.Context.Planteles.FirstAsync(x => x.Id == 10);
        var buyer = await scope.Context.Planteles.FirstAsync(x => x.Id == 11);
        Assert.Equal(222, seller.Vqcsrp);
        Assert.Equal(118, buyer.Vqcsrp);
    }

    [Fact]
    public async Task Guardar_RejectsPlantelThatBelongsToAnotherSocio()
    {
        // El lookup de planteles filtra por socio en el cliente, pero el server
        // recibe PlantOrigenId crudo: sin revalidar, un request armado a mano movia
        // stock del plantel de otra razon social.
        using var scope = CreateContext();
        Seed(scope.Context);

        var controller = CreateController(scope.Context);
        var request = BuildCreateRequest();
        // P002 pertenece al socio 2000, pero el vendedor declarado es el 1000.
        request.Transan.Plant = "P002";
        request.Transan.PlantOrigenId = 2;
        request.PlantOrigenId = 2;
        request.Transan.NvoPla = "P001";
        request.Transan.PlantDestinoId = 1;
        request.PlantDestinoId = 1;

        var result = await controller.Guardar(request);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        var response = Assert.IsType<Respuesta<TransanDTO>>(badRequest.Value);
        Assert.Equal(0, response.Exito);
        Assert.Contains("no pertenece", response.Mensaje);

        Assert.False(await scope.Context.Transans.AnyAsync(x => x.Id != 1));
        var untouched = await scope.Context.Planteles.FirstAsync(x => x.Id == 2);
        Assert.Equal(5, untouched.Varede);
    }

    [Fact]
    public async Task Guardar_DeniesUnauthenticatedCaller()
    {
        // Sin [Authorize] y con CanAccessTransfer devolviendo true para contextos
        // anonimos, Guardar quedaba abierto a cualquiera que llamara la API.
        using var scope = CreateContext();
        Seed(scope.Context);

        var controller = CreateController(scope.Context, new UserSocioAccessContext());

        var result = await controller.Guardar(BuildCreateRequest());

        var denied = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, denied.StatusCode);
        Assert.False(await scope.Context.Transans.AnyAsync(x => x.Id != 1));
    }

    [Fact]
    public async Task SearchPaged_LimitsASocioToTransfersOfItsActiveSocio()
    {
        using var scope = CreateContext();
        Seed(scope.Context);
        scope.Context.Transans.AddRange(
            new Transan { Id = 10, NroCert = "0010", FchUsu = new DateTime(2024, 2, 1), Sven = "3000", Scom = "2000" },
            new Transan { Id = 11, NroCert = "0011", FchUsu = new DateTime(2024, 3, 1), Sven = "3000", Scom = "4000" });
        await scope.Context.SaveChangesAsync();
        scope.Context.ChangeTracker.Clear();

        var controller = CreateController(scope.Context, new UserSocioAccessContext
        {
            IsAuthenticated = true,
            IsSocioUser = true,
            ActiveSocioId = 2,
            ActiveSocioCode = "2000"
        });

        var result = await controller.SearchPaged(0, 15);

        var ok = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status200OK, ok.StatusCode);
        var response = Assert.IsType<Respuesta<PagedResponse<TransanDTO>>>(ok.Value);
        // Comprador en ambas; la 11 es de otros socios. Orden por fecha de proceso descendente.
        Assert.Equal(new[] { 10, 1 }, response.List.Items.Select(x => x.Id));
        Assert.Equal(2, response.List.TotalCount);
    }

    [Fact]
    public async Task SearchPaged_DeniesASocioWithoutActiveSocio()
    {
        using var scope = CreateContext();
        Seed(scope.Context);

        var controller = CreateController(scope.Context, new UserSocioAccessContext
        {
            IsAuthenticated = true,
            IsSocioUser = true
        });

        var result = await controller.SearchPaged(0, 15);

        var denied = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, denied.StatusCode);
    }

    private static TransanController CreateController(
        hereford_prContext context,
        UserSocioAccessContext? accessContext = null,
        IMailSender? mailSender = null)
    {
        var mapperConfig = new MapperConfiguration(cfg => cfg.AddProfile<AutoMapperProfile>());
        var mapper = mapperConfig.CreateMapper();
        var repo = new TransanRepositorio(context);
        var accessService = new TestUserSocioContextService(accessContext);

        return new TransanController(
            context,
            repo,
            mapper,
            new TestWebHostEnvironment(),
            accessService,
            mailSender ?? new RecordingMailSender(),
            NullLogger<TransanController>.Instance)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(new[]
                    {
                        new Claim(ClaimTypes.Name, "admin"),
                        new Claim(ClaimTypes.Role, "ADMINISTRADOR")
                    }, "TestAuth"))
                }
            }
        };
    }

    private static TransanSaveRequestDTO BuildCreateRequest()
    {
        return new TransanSaveRequestDTO
        {
            Transan = new TransanDTO
            {
                NroCert = "1234",
                Fecvta = new DateTime(2024, 1, 15),
                CantHem = 2,
                CantMach = 0,
                CantChem = 0,
                CantCmach = 0,
                Tiphac = "PHPR",
                Hemsta = "CC",
                Tipani = "H",
                Tipohem = "VA",
                Sven = "1000",
                Vnom = "Vendedor A",
                Cnom = "Comprador B",
                Scom = "2000",
                Plant = "P001",
                NvoPla = "P002",
                PlantOrigenId = 1,
                PlantDestinoId = 2
            },
            VendedorId = 1,
            CompradorId = 2,
            MailComprador = "comprador@test.com",
            PlantOrigenId = 1,
            PlantDestinoId = 2
        };
    }

    private static TransanSaveRequestDTO BuildEditRequest(int id, DateTime originalDate)
    {
        return new TransanSaveRequestDTO
        {
            Transan = new TransanDTO
            {
                Id = id,
                NroCert = "1234",
                Fecvta = new DateTime(2024, 1, 15),
                FchUsu = originalDate,
                CantHem = 3,
                CantMach = 0,
                CantChem = 0,
                CantCmach = 0,
                Tiphac = "PHPR",
                Hemsta = "CC",
                Tipani = "H",
                Tipohem = "VA",
                Sven = "1000",
                Vnom = "Vendedor A",
                Cnom = "Comprador B",
                Scom = "2000",
                Plant = "P001",
                NvoPla = "P002",
                PlantOrigenId = 1,
                PlantDestinoId = 2
            },
            VendedorId = 1,
            CompradorId = 2,
            MailComprador = "comprador@test.com",
            PlantOrigenId = 1,
            PlantDestinoId = 2
        };
    }

    private static TestContextScope CreateContext()
    {
        var options = new DbContextOptionsBuilder<hereford_prContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        var context = new hereford_prContext(options);
        context.Database.EnsureCreated();
        return new TestContextScope(context);
    }

    private static void Seed(hereford_prContext context)
    {
        context.Socios.AddRange(
            new Socio
            {
                Id = 1,
                Scod = "1000",
                Nombre = "Vendedor A",
                Mail = "vendedor@test.com"
            },
            new Socio
            {
                Id = 2,
                Scod = "2000",
                Nombre = "Comprador B",
                Mail = "comprador@test.com"
            });

        context.Planteles.AddRange(
            new Plantel
            {
                Id = 1,
                Placod = "P001",
                Anioex = "2024",
                Nrocri = "1000",
                Estado = "A",
                Fecing = "2024/01/01",
                Varede = 10
            },
            new Plantel
            {
                Id = 2,
                Placod = "P002",
                Anioex = "2024",
                Nrocri = "2000",
                Estado = "A",
                Fecing = "2024/01/01",
                Varede = 5
            });

        context.Transans.Add(new Transan
        {
            Id = 1,
            NroCert = "0001",
            Fecvta = new DateTime(2024, 1, 10),
            FchUsu = new DateTime(2024, 1, 11),
            Sven = "1000",
            Vnom = "Vendedor A",
            Scom = "2000",
            Cnom = "Comprador B",
            Plant = "P001",
            NvoPla = "P002",
            PlantOrigenId = 1,
            PlantDestinoId = 2,
            CantHem = 2,
            CantMach = 0,
            CantChem = 0,
            CantCmach = 0,
            Tiphac = "PHPR",
            Hemsta = "CC",
            Tipani = "H",
            Tipohem = "VA",
            Incorp = 1
        });

        context.SaveChanges();
        context.ChangeTracker.Clear();
    }

    private sealed class TestUserSocioContextService : IUserSocioContextService
    {
        private readonly UserSocioAccessContext _context;

        public TestUserSocioContextService(UserSocioAccessContext? context = null)
        {
            _context = context ?? new UserSocioAccessContext
            {
                IsAuthenticated = true,
                IsSocioUser = false,
                IsPrivilegedUser = true,
                AllowedSocioIds = Array.Empty<int>()
            };
        }

        public Task<UserSocioAccessContext> ResolveAsync(ClaimsPrincipal principal, CancellationToken cancellationToken = default)
            => Task.FromResult(_context);

        public Task<bool> CanAccessSocioAsync(ClaimsPrincipal principal, int socioId, CancellationToken cancellationToken = default)
            => Task.FromResult(true);
    }

    private sealed class TestContextScope : IDisposable
    {
        public TestContextScope(hereford_prContext context)
        {
            Context = context;
        }

        public hereford_prContext Context { get; }

        public void Dispose()
        {
            Context.Dispose();
        }
    }

    private sealed class TestWebHostEnvironment : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "PaginaToros.Tests";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = string.Empty;
        public string EnvironmentName { get; set; } = "Test";
        public string ContentRootPath { get; set; } = Path.GetTempPath();
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
