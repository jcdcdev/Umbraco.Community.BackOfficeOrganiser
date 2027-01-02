using Moq;
using Umbraco.Cms.Core;
using CmsConstants = Umbraco.Cms.Core.Constants;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Community.BackOfficeOrganiser.Infrastructure.OrganiseActions;

namespace Umbraco.Community.BackOfficeOrganiser.Tests;

public class DefaultContentTypeOrganiseActionTests
{
    private readonly DefaultContentTypeOrganiseAction _action = new();

    [Fact]
    public void CanMove_ReturnsTrueForAnyContentType()
    {
        var contentType = TestHelpers.CreateContentType();

        Assert.True(_action.CanMove(contentType.Object, Mock.Of<IContentTypeService>()));
    }

    [Fact]
    public async Task MoveAsync_PageWithAllowedTemplate_MovesToPagesFolder()
    {
        var contentType = TestHelpers.CreateContentType(allowedTemplates: [TestHelpers.CreateTemplate().Object]);
        var folder = TestHelpers.CreateContainer(10, "Pages");
        var service = CreateContentTypeService([folder]);
        service.Setup(x => x.GetComposedOf(contentType.Object.Id)).Returns([]);

        await _action.MoveAsync(contentType.Object, service.Object);

        service.Verify(x => x.MoveAsync(contentType.Object.Key, folder.Key), Times.Once);
    }

    [Fact]
    public async Task MoveAsync_Composition_MovesToCompositionsFolder()
    {
        var contentType = TestHelpers.CreateContentType();
        var folder = TestHelpers.CreateContainer(10, "Compositions");
        var service = CreateContentTypeService([folder]);
        service.Setup(x => x.GetComposedOf(contentType.Object.Id)).Returns([Mock.Of<IContentType>()]);

        await _action.MoveAsync(contentType.Object, service.Object);

        service.Verify(x => x.MoveAsync(contentType.Object.Key, folder.Key), Times.Once);
    }

    [Fact]
    public async Task MoveAsync_ElementType_MovesToElementTypesFolder()
    {
        var contentType = TestHelpers.CreateContentType(isElement: true);
        var folder = TestHelpers.CreateContainer(10, "Element Types");
        var service = CreateContentTypeService([folder]);
        service.Setup(x => x.GetComposedOf(contentType.Object.Id)).Returns([]);

        await _action.MoveAsync(contentType.Object, service.Object);

        service.Verify(x => x.MoveAsync(contentType.Object.Key, folder.Key), Times.Once);
    }

    [Fact]
    public async Task MoveAsync_PlainContentType_MovesToRoot()
    {
        var contentType = TestHelpers.CreateContentType();
        var service = CreateContentTypeService([]);
        service.Setup(x => x.GetComposedOf(contentType.Object.Id)).Returns([]);

        await _action.MoveAsync(contentType.Object, service.Object);

        service.Verify(x => x.MoveAsync(contentType.Object.Key, CmsConstants.System.RootKey), Times.Once);
    }

    [Fact]
    public async Task MoveAsync_PageThatIsAlsoElement_PrioritisesPagesFolder()
    {
        var contentType = TestHelpers.CreateContentType(
            isElement: true,
            allowedTemplates: [TestHelpers.CreateTemplate().Object]);
        var pagesFolder = TestHelpers.CreateContainer(10, "Pages");
        var service = CreateContentTypeService([pagesFolder]);
        service.Setup(x => x.GetComposedOf(contentType.Object.Id)).Returns([Mock.Of<IContentType>()]);

        await _action.MoveAsync(contentType.Object, service.Object);

        service.Verify(x => x.MoveAsync(contentType.Object.Key, pagesFolder.Key), Times.Once);
    }

    private static Mock<IContentTypeService> CreateContentTypeService(IEnumerable<EntityContainer> containers)
    {
        var service = new Mock<IContentTypeService>();
        service.Setup(x => x.GetContainers(It.IsAny<int[]>())).Returns(containers);
        return service;
    }
}
