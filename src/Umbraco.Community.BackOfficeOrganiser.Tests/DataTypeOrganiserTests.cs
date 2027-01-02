using Moq;
using Umbraco.Cms.Core;
using CmsConstants = Umbraco.Cms.Core.Constants;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Community.BackOfficeOrganiser.Core.Composing;
using Umbraco.Community.BackOfficeOrganiser.Core.OrganiseActions;
using Umbraco.Community.BackOfficeOrganiser.Core.Organisers;

namespace Umbraco.Community.BackOfficeOrganiser.Tests;

public class DataTypeOrganiserTests
{
    [Fact]
    public async Task OrganiseAsync_WhenActionCanMove_CallsMoveAsync()
    {
        var dataType = TestHelpers.CreateDataType();
        var service = new Mock<IDataTypeService>();
        var containerService = new Mock<IDataTypeContainerService>();
        var action = new Mock<IDataTypeOrganiseAction>();
        action.Setup(x => x.CanMove(dataType.Object, service.Object, containerService.Object)).Returns(true);
        action.Setup(x => x.MoveAsync(dataType.Object, service.Object, containerService.Object)).Returns(Task.CompletedTask);
        var organiser = CreateOrganiser(service.Object, containerService.Object, action.Object);

        await organiser.OrganiseAsync(dataType.Object);

        action.Verify(x => x.MoveAsync(dataType.Object, service.Object, containerService.Object), Times.Once);
    }

    [Fact]
    public async Task OrganiseAsync_WhenNoActionCanMove_DoesNotMove()
    {
        var dataType = TestHelpers.CreateDataType();
        var service = new Mock<IDataTypeService>();
        var containerService = new Mock<IDataTypeContainerService>();
        var action = new Mock<IDataTypeOrganiseAction>();
        action.Setup(x => x.CanMove(dataType.Object, service.Object, containerService.Object)).Returns(false);
        var organiser = CreateOrganiser(service.Object, containerService.Object, action.Object);

        await organiser.OrganiseAsync(dataType.Object);

        action.Verify(x => x.MoveAsync(It.IsAny<IDataType>(), It.IsAny<IDataTypeService>(), It.IsAny<IDataTypeContainerService>()), Times.Never);
    }

    [Fact]
    public async Task OrganiseAllAsync_OrganisesEveryDataTypeAndDeletesOnlyEmptyContainers()
    {
        var contained = TestHelpers.CreateDataType(1);
        contained.SetupGet(x => x.ParentId).Returns(10);
        var other = TestHelpers.CreateDataType(2);
        other.SetupGet(x => x.ParentId).Returns(-1);
        var nonEmptyContainer = TestHelpers.CreateContainer(10, "Text");
        var emptyContainer = TestHelpers.CreateContainer(11, "Empty");
        var service = new Mock<IDataTypeService>();
        service.Setup(x => x.GetAllAsync(It.IsAny<Guid[]>())).ReturnsAsync([contained.Object, other.Object]);
        var containerService = new Mock<IDataTypeContainerService>();
        containerService.Setup(x => x.GetAllAsync()).ReturnsAsync([nonEmptyContainer, emptyContainer]);
        var action = new Mock<IDataTypeOrganiseAction>();
        action.Setup(x => x.CanMove(It.IsAny<IDataType>(), service.Object, containerService.Object)).Returns(true);
        action.Setup(x => x.MoveAsync(It.IsAny<IDataType>(), service.Object, containerService.Object)).Returns(Task.CompletedTask);
        var organiser = CreateOrganiser(service.Object, containerService.Object, action.Object);

        await organiser.OrganiseAllAsync();

        action.Verify(x => x.MoveAsync(contained.Object, service.Object, containerService.Object), Times.Once);
        action.Verify(x => x.MoveAsync(other.Object, service.Object, containerService.Object), Times.Once);
        containerService.Verify(x => x.DeleteAsync(emptyContainer.Key, CmsConstants.Security.SuperUserKey), Times.Once);
        containerService.Verify(x => x.DeleteAsync(nonEmptyContainer.Key, It.IsAny<Guid>()), Times.Never);
    }

    [Fact]
    public void GetOrganiseActions_ReturnsConfiguredActions()
    {
        var action = Mock.Of<IDataTypeOrganiseAction>();
        var organiser = CreateOrganiser(Mock.Of<IDataTypeService>(), Mock.Of<IDataTypeContainerService>(), action);

        Assert.Same(action, Assert.Single(organiser.GetOrganiseActions()));
    }

    private static DataTypeOrganiser CreateOrganiser(
        IDataTypeService service,
        IDataTypeContainerService containerService,
        params IDataTypeOrganiseAction[] actions) =>
        new(
            new RecordingLogger<DataTypeOrganiser>(),
            service,
            containerService,
            new DataTypeOrganiseActionCollection(() => actions));
}
