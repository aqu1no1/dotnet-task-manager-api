using System.Net;
using TaskManager.IntegrationTests.Infrastructure;

namespace TaskManager.IntegrationTests.Controllers;

[Collection(PostgreSqlCollection.Name)]
public class ApiReferenceTests(TaskApiFactory factory)
{
    private readonly HttpClient client = factory.CreateClient();

    [Fact]
    public async Task OpenApiDocument_InDevelopment_ShouldDescribeTaskEndpoints()
    {
        var response = await client.GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var document = await response.Content.ReadAsStringAsync();
        Assert.Contains("/api/tasks/{id}/status", document);
    }

    [Fact]
    public async Task ScalarReference_InDevelopment_ShouldReturnHtmlPage()
    {
        var response = await client.GetAsync("/scalar");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
    }
}
