using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OtusWebAuction.BL.Interfaces.Lot;
using OtusWebAuction.BL.Lots;
using OtusWebAuction.BL.Lots.Dto;
using OtusWebAuction.BL.Lots.Request;
using OtusWebAuction.BL.Users.Register;
using OtusWebAuction.DB.Context;
using OtusWebAuction.DB.Models;
using OtusWebAuction.Domain.Enums;
using OtusWebAuction.IntegrationTests.Infrastructure;

namespace OtusWebAuction.IntegrationTests
{

    [Collection(PostgresCollection.Name)]
    public sealed class LotIntegrationTests : DbIntegrationTest
    {
        private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

        public LotIntegrationTests(PostgresContainerFixture postgresContainerFixture)
            : base(postgresContainerFixture)
        {
        }

        [Fact]
        public async Task CreateLot_WithValidRequest_ReturnsCreatedLot()
        {
            int categoryId = await DatabaseTestHelper.EnsureTestCategoryAsync(Factory);

            AuthResponse authResponse = await AuthTestHelper.RegisterUserAsync(Client);
            AuthTestHelper.SetBearerToken(Client, authResponse.AccessToken);

            CreateLotRequest request = new CreateLotRequest
            {
                Name = "Золотые часы 19 век",
                Description = "Наручные золотые часы 19 век, женские",
                CategoryId = categoryId,
                StartPrice = 100m,
                BuyoutPrice = 500m,
                MinStep = 10m,
                EndAt = DateTime.UtcNow.AddDays(7)
            };

            HttpResponseMessage response = await Client.PostAsJsonAsync("/Lot/CreateLot", request, _jsonOptions);

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            LotDto? lot = await response.Content.ReadFromJsonAsync<LotDto>(_jsonOptions);

            Assert.NotNull(lot);
            Assert.True(lot.Id > 0);
            Assert.Equal(request.Name, lot.Name);
            Assert.Equal(request.Description, lot.Description);
            Assert.Equal(categoryId, lot.CategoryId);
            Assert.Equal(authResponse.User.Id, lot.SellerId);
            Assert.Equal(request.StartPrice, lot.StartPrice);
            Assert.Equal(request.BuyoutPrice, lot.BuyoutPrice);
            Assert.Equal(request.MinStep, lot.MinStep);
            Assert.NotNull(lot.EndAt);
            Assert.Equal(request.EndAt!.Value, lot.EndAt.Value, TimeSpan.FromSeconds(1));
            Assert.Equal(LotStatus.Active, lot.Status);
            Assert.Null(lot.ModerationStatus);
        }

        [Fact]
        public async Task CreateLot_WithoutPricesAndEndAt_ReturnsDraft()
        {
            AuthResponse authResponse = await AuthTestHelper.RegisterUserAsync(Client);
            AuthTestHelper.SetBearerToken(Client, authResponse.AccessToken);

            CreateLotRequest request = new CreateLotRequest
            {
                Name = "Черновик без цен",
                Description = "Цены и дата будут позже"
            };

            HttpResponseMessage response = await Client.PostAsJsonAsync("/Lot/CreateLot", request, _jsonOptions);

            string payload = await response.Content.ReadAsStringAsync();
            Assert.True(response.StatusCode == HttpStatusCode.Created, payload);

            LotDto? lot = JsonSerializer.Deserialize<LotDto>(payload, _jsonOptions);

            Assert.NotNull(lot);
            Assert.Equal(LotStatus.Draft, lot.Status);
            Assert.Null(lot.StartPrice);
            Assert.Null(lot.BuyoutPrice);
            Assert.Null(lot.MinStep);
            Assert.Null(lot.EndAt);
            Assert.Equal(authResponse.User.Id, lot.SellerId);
        }

        [Fact]
        public async Task CreateLot_WithZeroPrices_ReturnsDraft()
        {
            AuthResponse authResponse = await AuthTestHelper.RegisterUserAsync(Client);
            AuthTestHelper.SetBearerToken(Client, authResponse.AccessToken);

            CreateLotRequest request = new CreateLotRequest
            {
                Name = "Черновик с нулевыми ценами",
                StartPrice = 0m,
                BuyoutPrice = 0m,
                MinStep = 0m
            };

            HttpResponseMessage response = await Client.PostAsJsonAsync("/Lot/CreateLot", request, _jsonOptions);

            string payload = await response.Content.ReadAsStringAsync();
            Assert.True(response.StatusCode == HttpStatusCode.Created, payload);

            LotDto? lot = JsonSerializer.Deserialize<LotDto>(payload, _jsonOptions);

            Assert.NotNull(lot);
            Assert.Equal(LotStatus.Draft, lot.Status);
            Assert.Null(lot.StartPrice);
            Assert.Null(lot.BuyoutPrice);
            Assert.Null(lot.MinStep);
            Assert.Null(lot.EndAt);
        }

        [Fact]
        public async Task CreateLot_WithoutBuyoutPrice_ReturnsDraft()
        {
            int categoryId = await DatabaseTestHelper.EnsureTestCategoryAsync(Factory);

            AuthResponse authResponse = await AuthTestHelper.RegisterUserAsync(Client);
            AuthTestHelper.SetBearerToken(Client, authResponse.AccessToken);

            CreateLotRequest request = new CreateLotRequest
            {
                Name = "Черновик без выкупа",
                CategoryId = categoryId,
                StartPrice = 100m,
                MinStep = 10m
            };

            HttpResponseMessage response = await Client.PostAsJsonAsync("/Lot/CreateLot", request, _jsonOptions);

            string payload = await response.Content.ReadAsStringAsync();
            Assert.True(response.StatusCode == HttpStatusCode.Created, payload);

            LotDto? lot = JsonSerializer.Deserialize<LotDto>(payload, _jsonOptions);

            Assert.NotNull(lot);
            Assert.Equal(request.Name, lot.Name);
            Assert.Equal(categoryId, lot.CategoryId);
            Assert.Equal(authResponse.User.Id, lot.SellerId);
            Assert.Null(lot.BuyoutPrice);
            Assert.Equal(LotStatus.Draft, lot.Status);
        }

        [Fact]
        public async Task CreateLot_WithPastEndAt_ReturnsBadRequest()
        {
            int categoryId = await DatabaseTestHelper.EnsureTestCategoryAsync(Factory);

            AuthResponse authResponse = await AuthTestHelper.RegisterUserAsync(Client);
            AuthTestHelper.SetBearerToken(Client, authResponse.AccessToken);

            CreateLotRequest request = new CreateLotRequest
            {
                Name = "Просроченный лот",
                CategoryId = categoryId,
                StartPrice = 100m,
                BuyoutPrice = 500m,
                MinStep = 10m,
                EndAt = DateTime.UtcNow.AddMinutes(-5)
            };

            HttpResponseMessage response = await Client.PostAsJsonAsync("/Lot/CreateLot", request, _jsonOptions);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task UpdateLot_WithPastEndAt_ReturnsBadRequest()
        {
            int categoryId = await DatabaseTestHelper.EnsureTestCategoryAsync(Factory);

            AuthResponse authResponse = await AuthTestHelper.RegisterUserAsync(Client);
            AuthTestHelper.SetBearerToken(Client, authResponse.AccessToken);

            CreateLotRequest createRequest = new CreateLotRequest
            {
                Name = "Лот для переноса срока",
                CategoryId = categoryId,
                StartPrice = 100m,
                BuyoutPrice = 500m,
                MinStep = 10m,
                EndAt = DateTime.UtcNow.AddDays(7)
            };

            HttpResponseMessage created = await Client.PostAsJsonAsync("/Lot/CreateLot", createRequest, _jsonOptions);
            string createdPayload = await created.Content.ReadAsStringAsync();
            Assert.True(created.StatusCode == HttpStatusCode.Created, createdPayload);
            LotDto? lot = JsonSerializer.Deserialize<LotDto>(createdPayload, _jsonOptions);
            Assert.NotNull(lot);

            UpdateLotRequest updateRequest = new UpdateLotRequest
            {
                EndAt = DateTime.UtcNow.AddMinutes(-5)
            };

            HttpResponseMessage response = await Client.PatchAsJsonAsync($"/Lot/UpdateLot/{lot.Id}", updateRequest, _jsonOptions);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task UpdateLot_WithBets_RejectsStartPriceAndEndAtButAllowsName()
        {
            int categoryId = await DatabaseTestHelper.EnsureTestCategoryAsync(Factory);

            AuthResponse authResponse = await AuthTestHelper.RegisterUserAsync(Client);
            AuthTestHelper.SetBearerToken(Client, authResponse.AccessToken);

            CreateLotRequest createRequest = new()
            {
                Name = "Лот со ставкой",
                CategoryId = categoryId,
                StartPrice = 100m,
                BuyoutPrice = 500m,
                MinStep = 10m,
                EndAt = DateTime.UtcNow.AddDays(7)
            };

            HttpResponseMessage created = await Client.PostAsJsonAsync("/Lot/CreateLot", createRequest, _jsonOptions);
            string createdPayload = await created.Content.ReadAsStringAsync();
            Assert.True(created.StatusCode == HttpStatusCode.Created, createdPayload);
            LotDto? lot = JsonSerializer.Deserialize<LotDto>(createdPayload, _jsonOptions);
            Assert.NotNull(lot);

            await using AsyncServiceScope scope = Factory.Services.CreateAsyncScope();
            AuctionDbContext dbContext = scope.ServiceProvider.GetRequiredService<AuctionDbContext>();
            User customer = await dbContext.Users.SingleAsync(x => x.Id == authResponse.User.Id);
            Lot persisted = await dbContext.Lots.SingleAsync(x => x.Id == lot.Id);
            dbContext.Bets.Add(new Bet
            {
                Id = 0,
                LotId = persisted.Id,
                Lot = persisted,
                CustomerId = customer.Id,
                Customer = customer,
                CreatedDate = DateTime.UtcNow,
                AmountRate = 110m
            });
            await dbContext.SaveChangesAsync();

            HttpResponseMessage priceResponse = await Client.PatchAsJsonAsync(
                $"/Lot/UpdateLot/{lot.Id}",
                new UpdateLotRequest { StartPrice = 150m },
                _jsonOptions);
            Assert.Equal(HttpStatusCode.BadRequest, priceResponse.StatusCode);

            HttpResponseMessage endResponse = await Client.PatchAsJsonAsync(
                $"/Lot/UpdateLot/{lot.Id}",
                new UpdateLotRequest { EndAt = DateTime.UtcNow.AddDays(10) },
                _jsonOptions);
            Assert.Equal(HttpStatusCode.BadRequest, endResponse.StatusCode);

            HttpResponseMessage nameResponse = await Client.PatchAsJsonAsync(
                $"/Lot/UpdateLot/{lot.Id}",
                new UpdateLotRequest { Name = "Новое имя" },
                _jsonOptions);
            string namePayload = await nameResponse.Content.ReadAsStringAsync();
            Assert.True(nameResponse.StatusCode == HttpStatusCode.OK, namePayload);
            LotDto? renamed = JsonSerializer.Deserialize<LotDto>(namePayload, _jsonOptions);
            Assert.NotNull(renamed);
            Assert.Equal("Новое имя", renamed.Name);
            Assert.Equal(100m, renamed.StartPrice);
        }

        [Fact]
        public async Task FinishExpiredLots_ClosesOnlyExpiredActiveLots()
        {
            AuthResponse authResponse = await AuthTestHelper.RegisterUserAsync(Client);
            DateTime now = DateTime.UtcNow;

            await using AsyncServiceScope scope = Factory.Services.CreateAsyncScope();
            AuctionDbContext dbContext = scope.ServiceProvider.GetRequiredService<AuctionDbContext>();

            Lot expiredActive = CreateLot(authResponse.User.Id, LotStatus.Active, now.AddMinutes(-5), now);
            Lot futureActive = CreateLot(authResponse.User.Id, LotStatus.Active, now.AddDays(2), now);
            Lot expiredDraft = CreateLot(authResponse.User.Id, LotStatus.Draft, now.AddMinutes(-5), now);
            dbContext.Lots.AddRange(expiredActive, futureActive, expiredDraft);
            await dbContext.SaveChangesAsync();

            LotExpirationHandler handler = scope.ServiceProvider.GetRequiredService<LotExpirationHandler>();
            await handler.FinishExpiredLots(CancellationToken.None);

            dbContext.ChangeTracker.Clear();
            Dictionary<long, LotStatus> statuses = await dbContext.Lots
                .AsNoTracking()
                .Where(x => x.Id == expiredActive.Id || x.Id == futureActive.Id || x.Id == expiredDraft.Id)
                .ToDictionaryAsync(x => x.Id, x => x.Status);

            Assert.Equal(LotStatus.Finished, statuses[expiredActive.Id]);
            Assert.Equal(LotStatus.Active, statuses[futureActive.Id]);
            Assert.Equal(LotStatus.Draft, statuses[expiredDraft.Id]);

            ILotRepository repository = scope.ServiceProvider.GetRequiredService<ILotRepository>();
            int updated = await repository.ChangeLotStatusFrom(
                expiredDraft.Id,
                LotStatus.Active,
                LotStatus.Finished,
                CancellationToken.None);

            Assert.Equal(0, updated);
            LotStatus draftStatus = await dbContext.Lots
                .AsNoTracking()
                .Where(x => x.Id == expiredDraft.Id)
                .Select(x => x.Status)
                .SingleAsync();
            Assert.Equal(LotStatus.Draft, draftStatus);
        }

        private static Lot CreateLot(Guid sellerId, LotStatus status, DateTime endAt, DateTime now) => new()
        {
            Name = "Лот " + status,
            SellerId = sellerId,
            Status = status,
            EndAt = endAt,
            CreatedDate = now,
            LastUpdatedDate = now
        };
    }
}
