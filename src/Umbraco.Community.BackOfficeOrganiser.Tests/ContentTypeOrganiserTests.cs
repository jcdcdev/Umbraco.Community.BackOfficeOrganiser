using Microsoft.Extensions.Logging;
using Moq;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Community.BackOfficeOrganiser.Core.Composing;
using Umbraco.Community.BackOfficeOrganiser.Core.OrganiseActions;
using Umbraco.Community.BackOfficeOrganiser.Core.Organisers;

namespace Umbraco.Community.BackOfficeOrganiser.Tests;

public class ContentTypeOrganiserTests
{
    [Fact]
    public async Task OrganiseAsync_WhenActionCanMove_CallsMoveAsync()
    {
        var contentType = TestHelpers.CreateContentType();
        var service = new Mock<IContentTypeService>();
        var action = new Mock<IContentTypeOrganiseAction>();
        action.Setup(x => x.CanMove(contentType.Object, service.Object)).Returns(true);
        action.Setup(x => x.MoveAsync(contentType.Object, service.Object)).Returns(Task.CompletedTask);
        var organiser = CreateOrganiser(service.Object, action.Object);

        await organiser.OrganiseAsync(contentType.Object);

        action.Verify(x => x.MoveAsync(contentType.Object, service.Object), Times.Once);
    }

    [Fact]
    public async Task OrganiseAsync_TriesActionsInOrderUntilOneCanMove()
    {
        var contentType = TestHelpers.CreateContentType();
        var service = new Mock<IContentTypeService>();
        var first = new Mock<IContentTypeOrganiseAction>();
        first.Setup(x => x.CanMove(contentType.Object, service.Object)).Returns(false);
        var second = new Mock<IContentTypeOrganiseAction>();
        second.Setup(x => x.CanMove(contentType.Object, service.Object)).Returns(true);
        second.Setup(x => x.MoveAsync(contentType.Object, service.Object)).Returns(Task.CompletedTask);
        var third = new Mock<IContentTypeOrganiseAction>();
        third.Setup(x => x.CanMove(contentType.Object, service.Object)).Returns(true);
        var organiser = CreateOrganiser(service.Object, first.Object, second.Object, third.Object);

        await organiser.OrganiseAsync(contentType.Object);

        first.Verify(x => x.MoveAsync(It.IsAny<IContentType>(), It.IsAny<IContentTypeService>()), Times.Never);
        second.Verify(x => x.MoveAsync(contentType.Object, service.Object), Times.Once);
        third.Verify(x => x.MoveAsync(It.IsAny<IContentType>(), It.IsAny<IContentTypeService>()), Times.Never);
    }

    [Fact]
    public async Task OrganiseAsync_WhenNoActionCanMove_DoesNotMove()
    {
        var contentType = TestHelpers.CreateContentType();
        var service = new Mock<IContentTypeService>();
        var action = new Mock<IContentTypeOrganiseAction>();
        action.Setup(x => x.CanMove(contentType.Object, service.Object)).Returns(false);
        var organiser = CreateOrganiser(service.Object, action.Object);

        await organiser.OrganiseAsync(contentType.Object);

        action.Verify(x => x.MoveAsync(It.IsAny<IContentType>(), It.IsAny<IContentTypeService>()), Times.Never);
    }

    [Fact]
    public async Task OrganiseAllAsync_OrganisesEveryContentTypeAndDeletesOnlyEmptyContainers()
    {
        var contained = TestHelpers.CreateContentType(1);
        contained.SetupGet(x => x.ParentId).Returns(10);
        var other = TestHelpers.CreateContentType(2);
        var nonEmptyContainer = TestHelpers.CreateContainer(10, "Pages");
        var emptyContainer = TestHelpers.CreateContainer(11, "Empty");
        var service = new Mock<IContentTypeService>();
        service.Setup(x => x.GetAll()).Returns([contained.Object, other.Object]);
        service.Setup(x => x.GetContainers(It.IsAny<int[]>())).Returns([nonEmptyContainer, emptyContainer]);
        var action = new Mock<IContentTypeOrganiseAction>();
        action.Setup(x => x.CanMove(It.IsAny<IContentType>(), service.Object)).Returns(true);
        action.Setup(x => x.MoveAsync(It.IsAny<IContentType>(), service.Object)).Returns(Task.CompletedTask);
        var organiser = CreateOrganiser(service.Object, action.Object);

        await organiser.OrganiseAllAsync();

        action.Verify(x => x.MoveAsync(contained.Object, service.Object), Times.Once);
        action.Verify(x => x.MoveAsync(other.Object, service.Object), Times.Once);
        service.Verify(x => x.DeleteContainer(emptyContainer.Id, It.IsAny<int>()), Times.Once);
        service.Verify(x => x.DeleteContainer(nonEmptyContainer.Id, It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task OrganiseAllAsync_WhenServiceThrows_LogsErrorAndSwallowsException()
    {
        var service = new Mock<IContentTypeService>();
        service.Setup(x => x.GetAll()).Throws(new InvalidOperationException("boom"));
        var logger = new RecordingLogger<ContentTypeOrganiser>();
        var organiser = new ContentTypeOrganiser(
            logger,
            service.Object,
            new ContentTypeOrganiseActionCollection(() => []));

        await organiser.OrganiseAllAsync();

        Assert.Contains(logger.Entries, entry => entry.Level == LogLevel.Error && entry.Message.Contains(nameof(IContentType)));
    }

    [Fact]
    public void GetOrganiseActions_ReturnsConfiguredActions()
    {
        var action = Mock.Of<IContentTypeOrganiseAction>();
        var organiser = CreateOrganiser(Mock.Of<IContentTypeService>(), action);

        Assert.Same(action, Assert.Single(organiser.GetOrganiseActions()));
    }

    private static ContentTypeOrganiser CreateOrganiser(IContentTypeService service, params IContentTypeOrganiseAction[] actions) =>
        new(
            new RecordingLogger<ContentTypeOrganiser>(),
            service,
            new ContentTypeOrganiseActionCollection(() => actions));
}
