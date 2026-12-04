using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace ResultPattern.Tests;

public class WarningResultTests
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    [Fact]
    public void CleanWarningIsASuccessWithDataAndWarningSeverity()
    {
        var result = Application.ServiceResult<string>.Warning(
            "saved", "E-mail delivery was delayed.");

        Assert.IsType<Application.ServiceResult<string>.Succeeded>(result);
        Assert.True(result.IsSuccess);
        Assert.False(result.IsFail);
        Assert.True(result.HasData);
        Assert.Equal("saved", result.Data);
        Assert.Equal(HttpStatusCode.OK, result.StatusCode);
        Assert.Equal(Application.MessageTypeEnum.Warning, result.MessageType);
        Assert.Equal("E-mail delivery was delayed.", result.Message);
        Assert.Equal("E-mail delivery was delayed.", Assert.Single(result.Warnings));
        Assert.Null(result.ErrorMessages);
    }

    [Fact]
    public void NLayerGenericWarningCanHaveNoPayload()
    {
        var result = App.Services.ServiceResult<int>.Warning(
            "Saved without a response payload.");

        Assert.IsType<App.Services.ServiceResult<int>.Succeeded>(result);
        Assert.True(result.IsSuccess);
        Assert.False(result.HasData);
        Assert.Empty(result.ErrorMessages ?? []);
        Assert.Equal(App.Services.MessageTypeEnum.Warning, result.MessageType);
        Assert.Equal("Saved without a response payload.", Assert.Single(result.Warnings));
    }

    [Fact]
    public void NormalSuccessHasNoWarnings()
    {
        var result = Application.ServiceResult<int>.Success(7, "Saved.");

        Assert.True(result.IsSuccess);
        Assert.Equal(Application.MessageTypeEnum.Success, result.MessageType);
        Assert.Empty(result.Warnings);
        Assert.Equal("Saved.", result.Message);
    }

    [Fact]
    public void WarningsAreSnapshottedAndReadOnly()
    {
        var input = new List<string> { "First" };
        var result = App.Services.ServiceResult<string>.SuccessWithWarnings(
            "saved", input, "Saved with caveats.");

        input[0] = "Modified";
        input.Add("Second");

        Assert.Equal("First", Assert.Single(result.Warnings));
        Assert.Equal("Saved with caveats.", result.Message);
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void FailureRemainsFailedWithOptionalPartialData()
    {
        var result = Application.ServiceResult<int>.Fail(
            17, "Insufficient data.", HttpStatusCode.Conflict);

        Assert.IsType<Application.ServiceResult<int>.Failed>(result);
        Assert.False(result.IsSuccess);
        Assert.True(result.HasData);
        Assert.Equal(17, result.Data);
        Assert.Equal(HttpStatusCode.Conflict, result.StatusCode);
        Assert.Equal(Application.MessageTypeEnum.Error, result.MessageType);
        Assert.Equal("Insufficient data.", Assert.Single(result.ErrorMessages!));
        Assert.Empty(result.Warnings);
    }

    [Fact]
    public void NonGenericWarningIsSuccessInBothArchitectures()
    {
        var clean = Application.ServiceResult.Warning("Done with caveats.");
        var nlayer = App.Services.ServiceResult.Warning("Done with caveats.");

        Assert.True(clean.IsSuccess);
        Assert.True(nlayer.IsSuccess);
        Assert.Equal(HttpStatusCode.OK, clean.StatusCode);
        Assert.Equal(HttpStatusCode.OK, nlayer.StatusCode);
        Assert.Equal(Application.MessageTypeEnum.Warning, clean.MessageType);
        Assert.Equal(App.Services.MessageTypeEnum.Warning, nlayer.MessageType);
    }

    [Fact]
    public void InvalidStatusCodesAndWarningsAreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Application.ServiceResult<int>.Success(1, HttpStatusCode.BadRequest));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            App.Services.ServiceResult.Warning("Warning", HttpStatusCode.BadRequest));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Application.ServiceResult.Fail("Failure", HttpStatusCode.OK));
        Assert.Throws<ArgumentException>(() =>
            Application.ServiceResult.Warning("Warning", HttpStatusCode.NoContent));
        Assert.Throws<ArgumentException>(() =>
            App.Services.ServiceResult<int>.SuccessWithWarnings(1, [""]));
        Assert.Throws<ArgumentException>(() =>
            Application.ServiceResult<int>.Fail(new List<string>()));
    }

    [Fact]
    public void CleanWarningHttpResponseIsSuccessAndPreservesLegacyEnvelope()
    {
        var controller = new API.Controllers.CustomBaseController();
        var result = Application.ServiceResult<int>.Warning(42, "Partial notification failure.");
        var response = Assert.IsType<ObjectResult>(controller.CreateActionResult(result));

        Assert.Equal(200, response.StatusCode);

        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(response.Value, JsonOptions));
        Assert.Equal(42, doc.RootElement.GetProperty("data").GetInt32());
        Assert.Equal(JsonValueKind.Null, doc.RootElement.GetProperty("errorMessages").ValueKind);
        Assert.True(doc.RootElement.GetProperty("isSuccess").GetBoolean());
        Assert.Equal("Partial notification failure.", doc.RootElement.GetProperty("message").GetString());
        Assert.Equal("Partial notification failure.", doc.RootElement.GetProperty("warnings")[0].GetString());
    }

    [Fact]
    public void NLayerWarningWithoutDataHasNoPayloadAndHttp200()
    {
        var controller = new App.API.Controllers.CustomBaseController();
        var result = App.Services.ServiceResult<string>.Warning("Saved without data.");
        var response = Assert.IsType<ObjectResult>(controller.CreateActionResult(result));

        Assert.Equal(200, response.StatusCode);

        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(response.Value, JsonOptions));
        Assert.Equal(JsonValueKind.Null, doc.RootElement.GetProperty("data").ValueKind);
        Assert.True(doc.RootElement.GetProperty("isSuccess").GetBoolean());
        Assert.Equal("Saved without data.", doc.RootElement.GetProperty("warnings")[0].GetString());
    }

    [Fact]
    public void NLayerNonGenericWarningUsesTheSameEnvelope()
    {
        var controller = new App.API.Controllers.CustomBaseController();
        var result = App.Services.ServiceResult.Warning("Success with a warning.");
        var response = Assert.IsType<ObjectResult>(controller.CreateActionResult(result));

        Assert.Equal(200, response.StatusCode);
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(response.Value, JsonOptions));
        Assert.True(doc.RootElement.GetProperty("isSuccess").GetBoolean());
        Assert.Equal(JsonValueKind.Null, doc.RootElement.GetProperty("errorMessages").ValueKind);
        Assert.Equal("Success with a warning.", doc.RootElement.GetProperty("warnings")[0].GetString());
    }

    [Fact]
    public void ExistingFailureResponsesKeepTheirStatusAndErrorMessages()
    {
        var controller = new API.Controllers.CustomBaseController();
        var result = Application.ServiceResult<string>.Fail(
            new List<string> { "Not found", "Try a different identifier" },
            HttpStatusCode.NotFound);
        var response = Assert.IsType<ObjectResult>(controller.CreateActionResult(result));

        Assert.Equal(404, response.StatusCode);
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(response.Value, JsonOptions));
        Assert.False(doc.RootElement.GetProperty("isSuccess").GetBoolean());
        Assert.Empty(doc.RootElement.GetProperty("warnings").EnumerateArray());
        Assert.Equal("Not found", doc.RootElement.GetProperty("errorMessages")[0].GetString());
        Assert.Equal("Try a different identifier", doc.RootElement.GetProperty("errorMessages")[1].GetString());
    }
}
