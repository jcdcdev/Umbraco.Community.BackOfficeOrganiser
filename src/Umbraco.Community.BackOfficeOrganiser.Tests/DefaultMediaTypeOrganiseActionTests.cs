using Moq;
using Umbraco.Cms.Core;
using CmsConstants = Umbraco.Cms.Core.Constants;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Community.BackOfficeOrganiser.Infrastructure.OrganiseActions;

namespace Umbraco.Community.BackOfficeOrganiser.Tests;

public class DefaultMediaTypeOrganiseActionTests
{
    private readonly DefaultMediaTypeOrganiseAction _action = new();

    [Fact]
    public void CanMove_ReturnsTrueForAnyMediaType()
    {
        var mediaType = TestHelpers.CreateMediaType();

        Assert.True(_action.CanMove(mediaType.Object, Mock.Of<IMediaTypeService>()));
    }

    [Theory]
    [InlineData("Image", "Image")]
    [InlineData("umbracoMediaVideo", "Video")]
    [InlineData("umbracoMediaAudio", "Audio")]
    [InlineData("umbracoMediaArticle", "Text File")]
    [InlineData("umbracoMediaVectorGraphics", "Image")]
    public async Task MoveAsync_InternalMediaType_MovesToExpectedFolder(string alias, string expectedFolderName)
    {
        var mediaType = TestHelpers.CreateMediaType(alias: alias);
        var internalFolder = TestHelpers.CreateContainer(10, "Internal");
        var targetFolder = TestHelpers.CreateContainer(20, expectedFolderName);
        var service = CreateMediaTypeService([internalFolder, targetFolder]);

        await _action.MoveAsync(mediaType.Object, service.Object);

        service.Verify(x => x.MoveAsync(mediaType.Object.Key, targetFolder.Key), Times.Once);
    }

    [Theory]
    [InlineData("file")]
    [InlineData("folder")]
    public async Task MoveAsync_InternalNonSubfolderMediaType_MovesToInternalFolder(string alias)
    {
        var mediaType = TestHelpers.CreateMediaType(alias: alias);
        var internalFolder = TestHelpers.CreateContainer(10, "Internal");
        var service = CreateMediaTypeService([internalFolder]);

        await _action.MoveAsync(mediaType.Object, service.Object);

        service.Verify(x => x.MoveAsync(mediaType.Object.Key, internalFolder.Key), Times.Once);
    }

    [Fact]
    public async Task MoveAsync_NonInternalMediaType_MovesToRoot()
    {
        var mediaType = TestHelpers.CreateMediaType(alias: "customMedia");
        var service = CreateMediaTypeService([]);

        await _action.MoveAsync(mediaType.Object, service.Object);

        service.Verify(x => x.MoveAsync(mediaType.Object.Key, CmsConstants.System.RootKey), Times.Once);
    }

    [Fact]
    public async Task MoveAsync_ElementMediaType_MovesToElementTypesFolder()
    {
        var mediaType = TestHelpers.CreateMediaType(isElement: true, alias: "customElement");
        var elementFolder = TestHelpers.CreateContainer(10, "Element Types");
        var service = CreateMediaTypeService([elementFolder]);

        await _action.MoveAsync(mediaType.Object, service.Object);

        service.Verify(x => x.MoveAsync(mediaType.Object.Key, elementFolder.Key), Times.Once);
    }

    private static Mock<IMediaTypeService> CreateMediaTypeService(IEnumerable<EntityContainer> containers)
    {
        var service = new Mock<IMediaTypeService>();
        service.Setup(x => x.GetContainers(It.IsAny<int[]>())).Returns(containers);
        return service;
    }
}
