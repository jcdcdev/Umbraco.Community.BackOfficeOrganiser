using Microsoft.AspNetCore.Mvc;
using Moq;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Community.BackOfficeOrganiser.Core.Models;
using Umbraco.Community.BackOfficeOrganiser.Core.OrganiseActions;
using Umbraco.Community.BackOfficeOrganiser.Core.Services;
using Umbraco.Community.BackOfficeOrganiser.Web.Controllers;
using Umbraco.Community.BackOfficeOrganiser.Web.Models;

namespace Umbraco.Community.BackOfficeOrganiser.Tests;

public class ControllersAndModelsTests
{
    [Fact]
    public void OrganiseRequest_NoFlags_ReturnsNoTypes()
    {
        var request = new OrganiseRequest();

        Assert.Empty(request.GetOrganiseTypes());
    }

    [Theory]
    [InlineData(true, false, false, false, OrganiseType.DataTypes)]
    [InlineData(false, true, false, false, OrganiseType.ContentTypes)]
    [InlineData(false, false, true, false, OrganiseType.MediaTypes)]
    [InlineData(false, false, false, true, OrganiseType.MemberTypes)]
    public void OrganiseRequest_SingleFlag_ReturnsMatchingType(
        bool dataTypes,
        bool contentTypes,
        bool mediaTypes,
        bool memberTypes,
        OrganiseType expected)
    {
        var request = new OrganiseRequest
        {
            DataTypes = dataTypes,
            ContentTypes = contentTypes,
            MediaTypes = mediaTypes,
            MemberTypes = memberTypes
        };

        Assert.Equal([expected], request.GetOrganiseTypes());
    }

    [Fact]
    public void OrganiseRequest_AllFlags_ReturnsTypesInStableOrder()
    {
        var request = new OrganiseRequest
        {
            DataTypes = true,
            ContentTypes = true,
            MediaTypes = true,
            MemberTypes = true
        };

        Assert.Equal(
            [OrganiseType.DataTypes, OrganiseType.ContentTypes, OrganiseType.MediaTypes, OrganiseType.MemberTypes],
            request.GetOrganiseTypes());
    }

    [Fact]
    public async Task BackOfficeOrganiserController_Organise_CallsServiceForEachSelectedTypeAndReturnsSuccess()
    {
        var service = new Mock<IBackOfficeOrganiserService>();
        service.Setup(x => x.OrganiseAsync(It.IsAny<OrganiseType>()))
            .ReturnsAsync((OrganiseType type) => Attempt<OrganiseType>.Succeed(type));
        var controller = new BackOfficeOrganiserController(service.Object);

        var result = await controller.Organise(new OrganiseRequest { ContentTypes = true, DataTypes = true });

        var ok = Assert.IsType<OkObjectResult>(result);
        var response = Assert.IsType<OrganiseResponse>(ok.Value);
        Assert.False(response.Error);
        service.Verify(x => x.OrganiseAsync(OrganiseType.ContentTypes), Times.Once);
        service.Verify(x => x.OrganiseAsync(OrganiseType.DataTypes), Times.Once);
        service.Verify(x => x.OrganiseAsync(OrganiseType.MediaTypes), Times.Never);
    }

    [Fact]
    public async Task BackOfficeOrganiserController_Organise_WhenAnyAttemptFails_ReturnsBadRequest()
    {
        var service = new Mock<IBackOfficeOrganiserService>();
        service.Setup(x => x.OrganiseAsync(OrganiseType.ContentTypes)).ReturnsAsync(Attempt<OrganiseType>.Fail());
        service.Setup(x => x.OrganiseAsync(OrganiseType.DataTypes)).ReturnsAsync(Attempt<OrganiseType>.Succeed(OrganiseType.DataTypes));
        var controller = new BackOfficeOrganiserController(service.Object);

        var result = await controller.Organise(new OrganiseRequest { ContentTypes = true, DataTypes = true });

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        var response = Assert.IsType<OrganiseResponse>(badRequest.Value);
        Assert.True(response.Error);
        service.Verify(x => x.OrganiseAsync(OrganiseType.ContentTypes), Times.Once);
        service.Verify(x => x.OrganiseAsync(OrganiseType.DataTypes), Times.Once);
    }

    [Fact]
    public void BackOfficeOrganiserInfoController_Index_ReturnsActionInfoForEveryType()
    {
        var service = new Mock<IBackOfficeOrganiserService>();
        service.Setup(x => x.GetActions(OrganiseType.DataTypes)).Returns([new FakeDataTypeAction()]);
        service.Setup(x => x.GetActions(OrganiseType.ContentTypes)).Returns([new FakeContentTypeAction()]);
        service.Setup(x => x.GetActions(OrganiseType.MediaTypes)).Returns([new FakeMediaTypeAction()]);
        service.Setup(x => x.GetActions(OrganiseType.MemberTypes)).Returns([new FakeMemberTypeAction()]);
        var controller = new BackOfficeOrganiserInfoController(service.Object);

        var result = controller.Index();

        var ok = Assert.IsType<OkObjectResult>(result);
        var response = Assert.IsType<OrganiseInfoResponse>(ok.Value);
        Assert.Equal("fakeDataTypeAction", Assert.Single(response.DataTypes).Alias);
        Assert.Equal("Fake Data Action", Assert.Single(response.DataTypes).Name);
        Assert.Equal("Data description", Assert.Single(response.DataTypes).Description);
        Assert.Equal("fakeContentTypeAction", Assert.Single(response.ContentTypes).Alias);
        Assert.Equal("fakeMediaTypeAction", Assert.Single(response.MediaTypes).Alias);
        Assert.Equal("fakeMemberTypeAction", Assert.Single(response.MemberTypes).Alias);
    }

    [Fact]
    public void OrganiseResponse_SuccessAndFail_SetMessageAndError()
    {
        var success = OrganiseResponse.Success("done");
        var fail = OrganiseResponse.Fail("failed");
        var defaultSuccess = OrganiseResponse.Success();

        Assert.False(success.Error);
        Assert.Equal("done", success.Message);
        Assert.True(fail.Error);
        Assert.Equal("failed", fail.Message);
        Assert.Equal(string.Empty, defaultSuccess.Message);
    }

    private sealed class FakeDataTypeAction : IDataTypeOrganiseAction
    {
        public string Name => "Fake Data Action";
        public string Description => "Data description";
        public bool CanMove(IDataType dataType, IDataTypeService dataTypeService, IDataTypeContainerService dataTypeContainerService) => false;
        public Task MoveAsync(IDataType dataType, IDataTypeService dataTypeService, IDataTypeContainerService dataTypeContainerService) => Task.CompletedTask;
    }

    private sealed class FakeContentTypeAction : IContentTypeOrganiseAction
    {
        public string Name => "Fake Content Action";
        public string Description => "Content description";
        public bool CanMove(IContentType contentType, IContentTypeService contentTypeService) => false;
        public Task MoveAsync(IContentType contentType, IContentTypeService contentTypeService) => Task.CompletedTask;
    }

    private sealed class FakeMediaTypeAction : IMediaTypeOrganiseAction
    {
        public string Name => "Fake Media Action";
        public string Description => "Media description";
        public bool CanMove(IMediaType mediaType, IMediaTypeService mediaTypeService) => false;
        public Task MoveAsync(IMediaType mediaType, IMediaTypeService mediaTypeService) => Task.CompletedTask;
    }

    private sealed class FakeMemberTypeAction : IMemberTypeOrganiseAction
    {
        public string Name => "Fake Member Action";
        public string Description => "Member description";
        public bool CanMove(IMemberType memberType, IMemberTypeService memberTypeService) => false;
        public Task MoveAsync(IMemberType memberType, IMemberTypeService memberTypeService) => Task.CompletedTask;
    }
}
