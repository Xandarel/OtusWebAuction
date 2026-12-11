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
using OtusWebAuction.Contracts.Enums;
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

            AuthTestHelper.TestAuthUser authResponse = await AuthTestHelper.RegisterUserAsync(Factory, Client);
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
            Assert.Equal(authResponse.Id, lot.SellerId);
            Assert.Equal(request.StartPrice, lot.StartPrice);
            Assert.Equal(request.BuyoutPrice, lot.BuyoutPrice);
            Assert.Equal(request.MinStep, lot.MinStep);
            Assert.NotNull(lot.EndAt);
            Assert.Equal(request.EndAt!.Value, lot.EndAt.Value, TimeSpan.FromSeconds(1));
            Assert.Equal(LotStatus.Active, lot.Status);
            Assert.Equal(ModerationStatus.Approved, lot.ModerationStatus);
        }

        [Fact]
        public async Task GetLot_ByExistingId_ReturnsLot()
        {
            LotDto created = await CreateLotAsync();

            HttpResponseMessage response = await Client.GetAsync($"/Lot/GetLot/{created.Id}");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            LotDto? lot = await response.Content.ReadFromJsonAsync<LotDto>(_jsonOptions);

            Assert.NotNull(lot);
            Assert.Equal(created.Id, lot.Id);
            Assert.Equal(created.SellerId, lot.SellerId);
            Assert.Equal(created.Name, lot.Name);
            Assert.Equal(LotStatus.Draft, lot.Status);
        }

        [Fact]
        public async Task GetLot_ByMissingId_ReturnsNotFound()
        {
            await AuthenticateCurrentClientAsync();

            HttpResponseMessage response = await Client.GetAsync("/Lot/GetLot/999999");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task UpdateLot_ByOwner_ReturnsUpdatedLot()
        {
            LotDto created = await CreateLotAsync();

            UpdateLotRequest request = new()
            {
                Name = "Обновлённые золотые часы",
                Description = "Обновлённое описание",
                StartPrice = 200m,
                MinStep = 20m
            };

            HttpResponseMessage response = await Client.PatchAsJsonAsync($"/Lot/UpdateLot/{created.Id}", request, _jsonOptions);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            LotDto? updated = await response.Content.ReadFromJsonAsync<LotDto>(_jsonOptions);

            Assert.NotNull(updated);
            Assert.Equal(created.Id, updated.Id);
            Assert.Equal(request.Name, updated.Name);
            Assert.Equal(request.Description, updated.Description);
            Assert.Equal(request.StartPrice, updated.StartPrice);
            Assert.Equal(request.MinStep, updated.MinStep);
            Assert.Equal(created.BuyoutPrice, updated.BuyoutPrice);
        }

        [Fact]
        public async Task UpdateLot_ByAnotherUser_ReturnsForbidden()
        {
            LotDto created = await CreateLotAsync();
            using HttpClient otherClient = await AuthTestHelper.CreateAuthenticatedClientAsync(Factory);

            UpdateLotRequest request = new() { Name = "Чужое название" };

            HttpResponseMessage response = await otherClient.PatchAsJsonAsync($"/Lot/UpdateLot/{created.Id}", request, _jsonOptions);

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [Fact]
        public async Task DeleteLot_ByOwner_ReturnsNoContent_AndLotIsNotFound()
        {
            LotDto created = await CreateLotAsync();

            HttpResponseMessage deleteResponse = await Client.DeleteAsync($"/Lot/DeleteLot/{created.Id}");

            Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

            HttpResponseMessage getResponse = await Client.GetAsync($"/Lot/GetLot/{created.Id}");

            Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
        }

        [Fact]
        public async Task DeleteLot_ByAnotherUser_ReturnsForbidden()
        {
            LotDto created = await CreateLotAsync();
            using HttpClient otherClient = await AuthTestHelper.CreateAuthenticatedClientAsync(Factory);

            HttpResponseMessage response = await otherClient.DeleteAsync($"/Lot/DeleteLot/{created.Id}");

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [Fact]
        public async Task SendToModerate_ByOwner_SetsModeratingStatus()
        {
            LotDto created = await CreateLotAsync();
            await SetModerationStatusAsync(created.Id, ModerationStatus.Rejected);

            HttpResponseMessage response = await Client.PostAsync($"/Lot/SendToModerate/{created.Id}", null);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            LotDto? moderate = await response.Content.ReadFromJsonAsync<LotDto>(_jsonOptions);

            Assert.NotNull(moderate);
            Assert.Equal((ModerationStatus?)ModerationStatus.Moderating, moderate.ModerationStatus);
        }

        [Fact]
        public async Task ApproveModerate_AfterSendToModerate_ReturnsApprovedLot()
        {
            LotDto created = await CreateLotAsync();
            await SetModerationStatusAsync(created.Id, ModerationStatus.Rejected);
            await Client.PostAsync($"/Lot/SendToModerate/{created.Id}", null);

            using HttpClient adminClient = await AuthTestHelper.CreateAuthenticatedClientAsync(Factory, UserRole.Admin);
            HttpResponseMessage response = await adminClient.PostAsync($"/Lot/ApproveModerate/{created.Id}", null);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            LotDto? approved = await response.Content.ReadFromJsonAsync<LotDto>(_jsonOptions);

            Assert.NotNull(approved);
            Assert.Equal((ModerationStatus?)ModerationStatus.Approved, approved.ModerationStatus);
        }

        [Fact]
        public async Task RejectLot_AfterSendToModerate_ReturnsRejectedLot()
        {
            LotDto created = await CreateLotAsync();
            await SetModerationStatusAsync(created.Id, ModerationStatus.Rejected);
            await Client.PostAsync($"/Lot/SendToModerate/{created.Id}", null);

            using HttpClient adminClient = await AuthTestHelper.CreateAuthenticatedClientAsync(Factory, UserRole.Admin);
            HttpResponseMessage response = await adminClient.PostAsync($"/Lot/RejectLot/{created.Id}", null);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            LotDto? rejected = await response.Content.ReadFromJsonAsync<LotDto>(_jsonOptions);

            Assert.NotNull(rejected);
            Assert.Equal((ModerationStatus?)ModerationStatus.Rejected, rejected.ModerationStatus);
        }

        [Fact]
        public async Task ApproveModerate_WithoutModeration_ReturnsBadRequest()
        {
            LotDto created = await CreateLotAsync();
            using HttpClient adminClient = await AuthTestHelper.CreateAuthenticatedClientAsync(Factory, UserRole.Admin);

            HttpResponseMessage response = await adminClient.PostAsync($"/Lot/ApproveModerate/{created.Id}", null);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task CreateLot_WithBuyoutLessThanStartPrice_ReturnsBadRequest()
        {
            await AuthenticateCurrentClientAsync();
            int categoryId = await DatabaseTestHelper.EnsureTestCategoryAsync(Factory);

            CreateLotRequest request = new()
            {
                Name = "Лот с некорректными ценами",
                CategoryId = categoryId,
                StartPrice = 100m,
                BuyoutPrice = 50m,
                MinStep = 10m
            };

            HttpResponseMessage response = await Client.PostAsJsonAsync("/Lot/CreateLot", request, _jsonOptions);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Theory]
        [InlineData(-1, 500, 10)]
        [InlineData(100, -1, 10)]
        [InlineData(100, 500, -1)]
        public async Task CreateLot_WithNegativePrices_ReturnsBadRequest(int startPrice, int buyoutPrice, int minStep)
        {
            await AuthenticateCurrentClientAsync();
            int categoryId = await DatabaseTestHelper.EnsureTestCategoryAsync(Factory);

            CreateLotRequest request = new()
            {
                Name = "Лот с отрицательными ценами",
                CategoryId = categoryId,
                StartPrice = startPrice,
                BuyoutPrice = buyoutPrice,
                MinStep = minStep
            };

            HttpResponseMessage response = await Client.PostAsJsonAsync("/Lot/CreateLot", request, _jsonOptions);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task CreateLot_WithoutToken_ReturnsUnauthorized()
        {
            int categoryId = await DatabaseTestHelper.EnsureTestCategoryAsync(Factory);

            CreateLotRequest request = new()
            {
                Name = "Лот без авторизации",
                CategoryId = categoryId,
                StartPrice = 100m,
                BuyoutPrice = 500m,
                MinStep = 10m
            };

            HttpResponseMessage response = await Client.PostAsJsonAsync("/Lot/CreateLot", request, _jsonOptions);

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        private async Task<LotDto> CreateLotAsync()
        {
            await AuthenticateCurrentClientAsync();
            int categoryId = await DatabaseTestHelper.EnsureTestCategoryAsync(Factory);

            CreateLotRequest request = new()
            {
                Name = "Золотые часы 19 век",
                Description = "Наручные золотые часы 19 век, женские",
                CategoryId = categoryId,
                StartPrice = 100m,
                BuyoutPrice = 500m,
                MinStep = 10m
            };

            HttpResponseMessage response = await Client.PostAsJsonAsync("/Lot/CreateLot", request, _jsonOptions);
            response.EnsureSuccessStatusCode();

            LotDto? lot = await response.Content.ReadFromJsonAsync<LotDto>(_jsonOptions);
            Assert.NotNull(lot);

            return lot;
        }

        private async Task AuthenticateCurrentClientAsync()
        {
            await AuthTestHelper.RegisterUserAsync(Factory, Client);
        }

        private async Task SetModerationStatusAsync(long lotId, ModerationStatus? status)
        {
            await using AsyncServiceScope scope = Factory.Services.CreateAsyncScope();
            AuctionDbContext dbContext = scope.ServiceProvider.GetRequiredService<AuctionDbContext>();

            await dbContext.Lots
                .Where(x => x.Id == lotId)
                .ExecuteUpdateAsync(x => x.SetProperty(lot => lot.ModerationStatus, status));
        }

        [Fact]
        public async Task CreateLot_WithoutBuyoutPrice_ReturnsDraft()
        {
            int categoryId = await DatabaseTestHelper.EnsureTestCategoryAsync(Factory);

            AuthTestHelper.TestAuthUser authResponse = await AuthTestHelper.RegisterUserAsync(Factory, Client);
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
            Assert.Equal(authResponse.Id, lot.SellerId);
            Assert.Null(lot.BuyoutPrice);
            Assert.Equal(LotStatus.Draft, lot.Status);
        }

        [Fact]
        public async Task CreateLot_WithPastEndAt_ReturnsBadRequest()
        {
            int categoryId = await DatabaseTestHelper.EnsureTestCategoryAsync(Factory);

            await AuthTestHelper.RegisterUserAsync(Factory, Client);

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

            await AuthTestHelper.RegisterUserAsync(Factory, Client);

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
        public async Task FinishExpiredLots_ClosesOnlyExpiredActiveLots()
        {
            AuthTestHelper.TestAuthUser authResponse = await AuthTestHelper.RegisterUserAsync(Factory, Client);
            DateTime now = DateTime.UtcNow;

            await using AsyncServiceScope scope = Factory.Services.CreateAsyncScope();
            AuctionDbContext dbContext = scope.ServiceProvider.GetRequiredService<AuctionDbContext>();

            Lot expiredActive = CreateLot(authResponse.Id, LotStatus.Active, now.AddMinutes(-5), now);
            Lot futureActive = CreateLot(authResponse.Id, LotStatus.Active, now.AddDays(2), now);
            Lot expiredDraft = CreateLot(authResponse.Id, LotStatus.Draft, now.AddMinutes(-5), now);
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
