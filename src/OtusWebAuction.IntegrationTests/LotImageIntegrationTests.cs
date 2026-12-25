using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OtusWebAuction.BL.Lots.Dto;
using OtusWebAuction.BL.Lots.Request;
using OtusWebAuction.BL.Lots.Responce;
using OtusWebAuction.DB.Context;
using OtusWebAuction.Domain.Enums;
using OtusWebAuction.IntegrationTests.Infrastructure;

namespace OtusWebAuction.IntegrationTests
{
    [Collection(PostgresCollection.Name)]
    public sealed class LotImageIntegrationTests : DbIntegrationTest
    {
        private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

        private static readonly byte[] _jpegBytes = [0xFF, 0xD8, 0xFF, 0xD9];

        public LotImageIntegrationTests(PostgresContainerFixture postgresContainerFixture)
            : base(postgresContainerFixture)
        {
        }

        [Fact]
        public async Task CreateLot_WithImages_CreatesLotAndCoverTogether()
        {
            int categoryId = await DatabaseTestHelper.EnsureTestCategoryAsync(Factory);
            await AuthTestHelper.RegisterUserAsync(Factory, Client);

            using MultipartFormDataContent form = CreateJpegForm(fileCount: 2, coverIndex: 1);
            form.Add(new StringContent("Лот с картинками"), "name");
            form.Add(new StringContent(categoryId.ToString()), "categoryId");
            form.Add(new StringContent("100"), "startPrice");
            form.Add(new StringContent("500"), "buyoutPrice");
            form.Add(new StringContent("10"), "minStep");
            form.Add(new StringContent(DateTime.UtcNow.AddDays(7).ToString("O")), "endAt");

            HttpResponseMessage response = await Client.PostAsync("/Lot/CreateLot", form);
            string payload = await response.Content.ReadAsStringAsync();

            Assert.True(response.StatusCode == HttpStatusCode.Created, payload);

            LotDto? lot = JsonSerializer.Deserialize<LotDto>(payload, _jsonOptions);
            Assert.NotNull(lot);
            Assert.Equal(LotStatus.Active, lot.Status);
            Assert.Equal(2, lot.Images.Count);
            LotImageDto cover = Assert.Single(lot.Images, image => image.IsCover);
            Assert.Equal(1, cover.SortOrder);
            Assert.Equal($"/Lot/GetImage/{cover.Id}", lot.CoverImageUrl);
        }

        [Fact]
        public async Task CreateLot_WithUnsupportedImage_DoesNotCreateLot()
        {
            int categoryId = await DatabaseTestHelper.EnsureTestCategoryAsync(Factory);
            await AuthTestHelper.RegisterUserAsync(Factory, Client);

            using MultipartFormDataContent form = new();
            form.Add(new StringContent("Лот с плохим файлом"), "name");
            form.Add(new StringContent(categoryId.ToString()), "categoryId");
            form.Add(new StringContent("100"), "startPrice");
            form.Add(new StringContent("500"), "buyoutPrice");
            form.Add(new StringContent("10"), "minStep");
            form.Add(new StringContent(DateTime.UtcNow.AddDays(7).ToString("O")), "endAt");
            ByteArrayContent file = new("not-an-image"u8.ToArray());
            file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
            form.Add(file, "files", "document.pdf");
            form.Add(new StringContent("0"), "coverIndex");

            HttpResponseMessage response = await Client.PostAsync("/Lot/CreateLot", form);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

            await using AsyncServiceScope scope = Factory.Services.CreateAsyncScope();
            AuctionDbContext dbContext = scope.ServiceProvider.GetRequiredService<AuctionDbContext>();
            bool exists = await dbContext.Lots.AnyAsync(lot => lot.Name == "Лот с плохим файлом");
            Assert.False(exists);
        }

        [Fact]
        public async Task UploadImages_WithCoverIndex_SetsExplicitCover()
        {
            LotDto lot = await CreatePublishedLotAsync();

            LotDto uploaded = await UploadJpegImagesAsync(lot.Id, fileCount: 3, coverIndex: 1);

            Assert.Equal(3, uploaded.Images.Count);
            LotImageDto cover = Assert.Single(uploaded.Images, image => image.IsCover);
            Assert.Equal(1, cover.SortOrder);
            Assert.Equal($"/Lot/GetImage/{cover.Id}", uploaded.CoverImageUrl);
            Assert.Equal($"/Lot/GetImage/{cover.Id}", cover.Url);
        }

        [Fact]
        public async Task GetLotsShowcase_ReturnsOnlyCoverImageUrl()
        {
            LotDto lot = await CreatePublishedLotAsync();
            LotDto uploaded = await UploadJpegImagesAsync(lot.Id, fileCount: 2, coverIndex: 0);

            HttpResponseMessage response = await Client.GetAsync("/Lot/GetLotsShowcase?page=1&pageSize=10");
            string payload = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            LotShowCaseResponce? showcase = JsonSerializer.Deserialize<LotShowCaseResponce>(payload, _jsonOptions);
            Assert.NotNull(showcase);
            LotShowcaseDto item = Assert.Single(showcase.Lots, candidate => candidate.Id == lot.Id);
            Assert.Equal(uploaded.CoverImageUrl, item.CoverImageUrl);

            using JsonDocument document = JsonDocument.Parse(payload);
            JsonElement lotJson = document.RootElement
                .GetProperty("lots")
                .EnumerateArray()
                .Single(element => element.GetProperty("id").GetInt64() == lot.Id);
            Assert.True(lotJson.TryGetProperty("coverImageUrl", out _));
            Assert.False(lotJson.TryGetProperty("images", out _));
        }

        [Fact]
        public async Task GetLot_ReturnsAllImages()
        {
            LotDto lot = await CreatePublishedLotAsync();
            LotDto uploaded = await UploadJpegImagesAsync(lot.Id, fileCount: 3, coverIndex: 2);

            HttpResponseMessage response = await Client.GetAsync($"/Lot/GetLot/{lot.Id}");
            string payload = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            LotDto? card = JsonSerializer.Deserialize<LotDto>(payload, _jsonOptions);
            Assert.NotNull(card);
            Assert.Equal(3, card.Images.Count);
            Assert.Equal(uploaded.Images.Select(image => image.Id), card.Images.Select(image => image.Id));
            Assert.Equal(uploaded.CoverImageUrl, card.CoverImageUrl);
            Assert.Equal(1, card.Images.Count(image => image.IsCover));
        }

        [Fact]
        public async Task SetCoverImage_ChangesCover()
        {
            LotDto lot = await CreatePublishedLotAsync();
            LotDto uploaded = await UploadJpegImagesAsync(lot.Id, fileCount: 2, coverIndex: 0);
            LotImageDto nextCover = uploaded.Images.Single(image => image.SortOrder == 1);

            HttpResponseMessage response = await Client.PostAsync(
                $"/Lot/SetCoverImage/{lot.Id}/{nextCover.Id}",
                content: null);
            string payload = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            LotDto? updated = JsonSerializer.Deserialize<LotDto>(payload, _jsonOptions);
            Assert.NotNull(updated);
            Assert.Equal($"/Lot/GetImage/{nextCover.Id}", updated.CoverImageUrl);
            Assert.True(updated.Images.Single(image => image.Id == nextCover.Id).IsCover);
            Assert.False(updated.Images.Single(image => image.SortOrder == 0).IsCover);
        }

        [Fact]
        public async Task DeleteImage_WhenCoverDeleted_PromotesNextBySortOrder()
        {
            LotDto lot = await CreatePublishedLotAsync();
            LotDto uploaded = await UploadJpegImagesAsync(lot.Id, fileCount: 3, coverIndex: 0);
            LotImageDto cover = uploaded.Images.Single(image => image.IsCover);
            LotImageDto expectedCover = uploaded.Images.Single(image => image.SortOrder == 1);

            HttpResponseMessage response = await Client.DeleteAsync($"/Lot/DeleteImage/{lot.Id}/{cover.Id}");
            string payload = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            LotDto? updated = JsonSerializer.Deserialize<LotDto>(payload, _jsonOptions);
            Assert.NotNull(updated);
            Assert.Equal(2, updated.Images.Count);
            Assert.DoesNotContain(updated.Images, image => image.Id == cover.Id);
            Assert.Equal($"/Lot/GetImage/{expectedCover.Id}", updated.CoverImageUrl);
            Assert.True(updated.Images.Single(image => image.Id == expectedCover.Id).IsCover);
        }

        [Fact]
        public async Task ImageMutations_ByAnotherUser_ReturnForbidden()
        {
            LotDto lot = await CreatePublishedLotAsync();
            LotDto uploaded = await UploadJpegImagesAsync(lot.Id, fileCount: 2, coverIndex: 0);
            long imageId = uploaded.Images[0].Id;

            using HttpClient stranger = await AuthTestHelper.CreateAuthenticatedClientAsync(Factory);

            using MultipartFormDataContent form = CreateJpegForm(fileCount: 1, coverIndex: 0);
            HttpResponseMessage upload = await stranger.PostAsync($"/Lot/UploadImages/{lot.Id}", form);
            HttpResponseMessage setCover = await stranger.PostAsync(
                $"/Lot/SetCoverImage/{lot.Id}/{imageId}",
                content: null);
            HttpResponseMessage delete = await stranger.DeleteAsync($"/Lot/DeleteImage/{lot.Id}/{imageId}");

            Assert.Equal(HttpStatusCode.Forbidden, upload.StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, setCover.StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, delete.StatusCode);
        }

        [Fact]
        public async Task UploadImages_WithUnsupportedType_ReturnsBadRequest()
        {
            LotDto lot = await CreatePublishedLotAsync();

            using MultipartFormDataContent form = new();
            ByteArrayContent file = new("not-an-image"u8.ToArray());
            file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
            form.Add(file, "files", "document.pdf");
            form.Add(new StringContent("0"), "coverIndex");

            HttpResponseMessage response = await Client.PostAsync($"/Lot/UploadImages/{lot.Id}", form);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task GetImage_PublicCover_AllowsAnonymousAccess()
        {
            LotDto lot = await CreatePublishedLotAsync();
            LotDto uploaded = await UploadJpegImagesAsync(lot.Id, fileCount: 1, coverIndex: 0);
            string coverUrl = uploaded.CoverImageUrl!;

            using HttpClient anonymous = Factory.CreateClient(new WebApplicationFactoryClientOptions
            {
                HandleCookies = true
            });

            HttpResponseMessage response = await anonymous.GetAsync(coverUrl);
            byte[] content = await response.Content.ReadAsByteArrayAsync();

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("image/jpeg", response.Content.Headers.ContentType?.MediaType);
            Assert.Equal(_jpegBytes, content);
        }

        private async Task<LotDto> CreatePublishedLotAsync()
        {
            int categoryId = await DatabaseTestHelper.EnsureTestCategoryAsync(Factory);
            await AuthTestHelper.RegisterUserAsync(Factory, Client);

            CreateLotRequest request = new()
            {
                Name = "Лот с галереей",
                CategoryId = categoryId,
                StartPrice = 100m,
                BuyoutPrice = 500m,
                MinStep = 10m,
                EndAt = DateTime.UtcNow.AddDays(7)
            };

            HttpResponseMessage response = await Client.PostAsJsonAsync("/Lot/CreateLot", request, _jsonOptions);
            string payload = await response.Content.ReadAsStringAsync();
            Assert.True(response.StatusCode == HttpStatusCode.Created, payload);

            LotDto? lot = JsonSerializer.Deserialize<LotDto>(payload, _jsonOptions);
            Assert.NotNull(lot);
            return lot;
        }

        private async Task<LotDto> UploadJpegImagesAsync(long lotId, int fileCount, int coverIndex)
        {
            using MultipartFormDataContent form = CreateJpegForm(fileCount, coverIndex);
            HttpResponseMessage response = await Client.PostAsync($"/Lot/UploadImages/{lotId}", form);
            string payload = await response.Content.ReadAsStringAsync();
            Assert.True(response.StatusCode == HttpStatusCode.OK, payload);

            LotDto? lot = JsonSerializer.Deserialize<LotDto>(payload, _jsonOptions);
            Assert.NotNull(lot);
            return lot;
        }

        private static MultipartFormDataContent CreateJpegForm(int fileCount, int coverIndex)
        {
            MultipartFormDataContent form = new();
            for (int i = 0; i < fileCount; i++)
            {
                ByteArrayContent file = new(_jpegBytes);
                file.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
                form.Add(file, "files", $"photo-{i}.jpg");
            }

            form.Add(new StringContent(coverIndex.ToString()), "coverIndex");
            return form;
        }
    }
}
