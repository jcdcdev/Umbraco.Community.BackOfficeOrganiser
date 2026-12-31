using Microsoft.Extensions.Options;
using Moq;
using Umbraco.Cms.Core;
using CmsConstants = Umbraco.Cms.Core.Constants;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Community.BackOfficeOrganiser.Core.Models;
using Umbraco.Community.BackOfficeOrganiser.Infrastructure.OrganiseActions;

namespace Umbraco.Community.BackOfficeOrganiser.Tests;

public class DefaultDataTypeOrganiseActionTests
{
    [Fact]
    public void CanMove_ReturnsTrueForAnyDataType()
    {
        var action = CreateAction();

        Assert.True(action.CanMove(
            TestHelpers.CreateDataType().Object,
            Mock.Of<IDataTypeService>(),
            Mock.Of<IDataTypeContainerService>()));
    }

    [Fact]
    public async Task MoveAsync_InternalEditor_MovesIntoInternalFolderAndEditorSubfolder()
    {
        var options = new BackOfficeOrganiserOptions();
        var action = CreateAction(options);
        var dataType = TestHelpers.CreateDataType(
            editorAlias: "Umbraco.TextBox",
            key: CmsConstants.DataTypes.Guids.TextstringGuid);
        var folders = new FolderRecorder();
        var service = new Mock<IDataTypeService>();
        var containerService = CreateContainerService(folders);

        await action.MoveAsync(dataType.Object, service.Object, containerService.Object);

        Assert.Equal([options.DataTypes.InternalFolderName, "Text"], folders.CreatedNames);
        service.Verify(x => x.MoveAsync(dataType.Object, folders.LastKey, CmsConstants.Security.SuperUserKey), Times.Once);
    }

    [Fact]
    public async Task MoveAsync_CustomUmbracoEditor_MovesIntoCustomFolderAndEditorSubfolder()
    {
        var options = new BackOfficeOrganiserOptions();
        var action = CreateAction(options);
        var dataType = TestHelpers.CreateDataType(editorAlias: "Umbraco.TextBox");
        var folders = new FolderRecorder();
        var service = new Mock<IDataTypeService>();
        var containerService = CreateContainerService(folders);

        await action.MoveAsync(dataType.Object, service.Object, containerService.Object);

        Assert.Equal([options.DataTypes.CustomFolderName, "Text"], folders.CreatedNames);
        service.Verify(x => x.MoveAsync(dataType.Object, folders.LastKey, CmsConstants.Security.SuperUserKey), Times.Once);
    }

    [Theory]
    [InlineData("Acme.Widget", "Acme")]
    [InlineData("Acme.Custom.Widget", "Acme.Custom")]
    public async Task MoveAsync_ThirdPartyEditor_MovesIntoThirdPartyFolderAndNamespaceSubfolder(string editorAlias, string expectedSubfolder)
    {
        var options = new BackOfficeOrganiserOptions();
        var action = CreateAction(options);
        var dataType = TestHelpers.CreateDataType(editorAlias: editorAlias);
        var folders = new FolderRecorder();
        var service = new Mock<IDataTypeService>();
        var containerService = CreateContainerService(folders);

        await action.MoveAsync(dataType.Object, service.Object, containerService.Object);

        Assert.Equal([options.DataTypes.ThirdPartyFolderName, expectedSubfolder], folders.CreatedNames);
        service.Verify(x => x.MoveAsync(dataType.Object, folders.LastKey, CmsConstants.Security.SuperUserKey), Times.Once);
    }

    [Fact]
    public async Task MoveAsync_EditorAliasWithoutNamespace_LogsWarningAndMovesIntoParentFolder()
    {
        var options = new BackOfficeOrganiserOptions();
        var logger = new RecordingLogger<DefaultDataTypeOrganiseAction>();
        var action = CreateAction(options, logger);
        var dataType = TestHelpers.CreateDataType(editorAlias: "customEditor");
        var folders = new FolderRecorder();
        var service = new Mock<IDataTypeService>();
        var containerService = CreateContainerService(folders);

        await action.MoveAsync(dataType.Object, service.Object, containerService.Object);

        Assert.Equal([options.DataTypes.ThirdPartyFolderName], folders.CreatedNames);
        Assert.Single(logger.Entries);
        Assert.Contains("Failed to determine folder name", logger.Entries[0].Message);
        service.Verify(x => x.MoveAsync(dataType.Object, folders.LastKey, CmsConstants.Security.SuperUserKey), Times.Once);
    }

    [Theory]
    [InlineData("Umbraco.BlockList", "Block List")]
    [InlineData("Umbraco.SingleBlock", "Block List")]
    [InlineData("Umbraco.BlockGrid", "Grid")]
    [InlineData("Umbraco.Grid", "Grid")]
    [InlineData("Umbraco.ImageCropper", "Image Cropper")]
    [InlineData("Umbraco.ListView", "List View")]
    [InlineData("Umbraco.TrueFalse", "Checkbox")]
    [InlineData("Umbraco.UploadField", "Upload")]
    [InlineData("Umbraco.Tags", "Tags")]
    [InlineData("Umbraco.CheckBoxList", "List")]
    [InlineData("Umbraco.DropDown.Flexible", "List")]
    [InlineData("Umbraco.RadioButtonList", "List")]
    [InlineData("Umbraco.ColorPicker.EyeDropper", "Picker")]
    [InlineData("Umbraco.ColorPicker", "Picker")]
    [InlineData("Umbraco.ContentPicker", "Picker")]
    [InlineData("Umbraco.MemberPicker", "Picker")]
    [InlineData("Umbraco.MediaPicker3", "Picker")]
    [InlineData("Umbraco.MultiUrlPicker", "Picker")]
    [InlineData("Umbraco.MemberGroupPicker", "Picker")]
    [InlineData("Umbraco.MultiNodeTreePicker", "Picker")]
    [InlineData("Umbraco.PickerRelations", "Picker")]
    [InlineData("Umbraco.Integer", "Number")]
    [InlineData("Umbraco.Decimal", "Number")]
    [InlineData("Umbraco.Slider", "Number")]
    [InlineData("Umbraco.DateTime", "Date")]
    [InlineData("Umbraco.DateOnly", "Date")]
    [InlineData("Umbraco.DateTimeUnspecified", "Date")]
    [InlineData("Umbraco.DateTimeWithTimeZone", "Date")]
    [InlineData("Umbraco.Plain.DateTime", "Date")]
    [InlineData("Umbraco.TextBox", "Text")]
    [InlineData("Umbraco.TextArea", "Text")]
    [InlineData("Umbraco.EmailAddress", "Text")]
    [InlineData("Umbraco.Label", "Text")]
    [InlineData("Umbraco.MultipleTextstring", "Text")]
    [InlineData("Umbraco.RichText", "Rich Text")]
    [InlineData("Umbraco.MarkdownEditor", "Rich Text")]
    public async Task MoveAsync_UmbracoEditorAlias_MapsToExpectedSubfolder(string editorAlias, string expectedSubfolder)
    {
        var options = new BackOfficeOrganiserOptions();
        var action = CreateAction(options);
        var dataType = TestHelpers.CreateDataType(editorAlias: editorAlias);
        var folders = new FolderRecorder();
        var service = new Mock<IDataTypeService>();
        var containerService = CreateContainerService(folders);

        await action.MoveAsync(dataType.Object, service.Object, containerService.Object);

        Assert.Equal([options.DataTypes.CustomFolderName, expectedSubfolder], folders.CreatedNames);
        service.Verify(x => x.MoveAsync(dataType.Object, folders.LastKey, CmsConstants.Security.SuperUserKey), Times.Once);
    }

    [Fact]
    public async Task MoveAsync_CustomFolderNames_UseConfiguredOptions()
    {
        var options = new BackOfficeOrganiserOptions();
        options.DataTypes.InternalFolderName = "Core";
        options.DataTypes.CustomFolderName = "Umbraco";
        options.DataTypes.ThirdPartyFolderName = "Other";
        var action = CreateAction(options);
        var dataType = TestHelpers.CreateDataType(
            editorAlias: "Acme.Custom.Widget");
        var folders = new FolderRecorder();
        var service = new Mock<IDataTypeService>();
        var containerService = CreateContainerService(folders);

        await action.MoveAsync(dataType.Object, service.Object, containerService.Object);

        Assert.Equal(["Other", "Acme.Custom"], folders.CreatedNames);
    }

    private static DefaultDataTypeOrganiseAction CreateAction(
        BackOfficeOrganiserOptions? options = null,
        RecordingLogger<DefaultDataTypeOrganiseAction>? logger = null) =>
        new(
            Microsoft.Extensions.Options.Options.Create(options ?? new BackOfficeOrganiserOptions()),
            logger ?? new RecordingLogger<DefaultDataTypeOrganiseAction>());

    private static Mock<IDataTypeContainerService> CreateContainerService(FolderRecorder recorder)
    {
        var containerService = new Mock<IDataTypeContainerService>();
        containerService.Setup(x => x.GetAllAsync()).ReturnsAsync([]);
        containerService
            .Setup(x => x.CreateAsync(
                It.IsAny<Guid?>(),
                It.IsAny<string>(),
                It.IsAny<Guid?>(),
                It.IsAny<Guid>()))
            .Returns((Guid? key, string name, Guid? parentKey, Guid userKey) =>
            {
                var container = new EntityContainer(CmsConstants.ObjectTypes.DataType)
                {
                    Id = recorder.NextId(),
                    Key = key ?? Guid.NewGuid(),
                    Name = name,
                    ParentId = -1
                };
                recorder.Record(name, container.Key);
                return Task.FromResult(
                    Attempt<EntityContainer?, EntityContainerOperationStatus>.Succeed(
                        EntityContainerOperationStatus.Success,
                        container));
            });
        return containerService;
    }

    private sealed class FolderRecorder
    {
        private int _id = 10;

        public List<string> CreatedNames { get; } = [];

        public Guid LastKey { get; private set; }

        public int NextId() => _id++;

        public void Record(string name, Guid key)
        {
            CreatedNames.Add(name);
            LastKey = key;
        }
    }
}
