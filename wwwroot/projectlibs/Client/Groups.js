//Filter Data
const GroupName = document.getElementById('GroupName');
const btnFilter = document.getElementById('btnFilter');
const btnClear = document.getElementById('btnClear');
const FilterGroupName = document.getElementById('FilterGroupName');
btnFilter.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    grid.url.searchParams.set("GroupName", FilterGroupName.value);
    grid.reload();
})
btnClear.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    FilterGroupName.value = "";
    grid.url.searchParams.set("GroupName", FilterGroupName.value);
    grid.reload();
});
//On input check
$("input[type=checkbox]").change(function () {
    if ($(this).prop("checked")) {
        $(this).val(true);
    } else {
        $(this).val(false);
    }
})
$(document).ready(function () {
    if ($('#IsOptinGroup').is(":checked")) {
        $("#divOptinGroupName").show();
    }
    else {
        $("#divOptinGroupName").hide();
    }
});
$('#IsOptinGroup').change(function () {
    DisplayOptin();
});
function DisplayOptin() {
    if ($('#IsOptinGroup').is(":checked")) {
        $("#divOptinGroupName").show();
    }
    else {
        $("#divOptinGroupName").hide();
    }
}
//Add new group //Modal open
$('#addGroup').click(function () {
    $('#myModel').modal('show');
    $('#modal-title').text('Create Group');
    DisplayOptin();
    ClearData($("#AddOrEditForm"));
});
//Clear the input data
function ClearData($form) {
    $form.find(':input:not(:submit)').val('');
    $form.find(':checkbox, :radio').prop('checked', false);
}
//Validate the inputs
function SaveGroup() {
    if (GroupName == "") {
        alert("Please enter group name.")
        $('#GroupName').focus();
        return false;
    }
    if ($('#IsOptinGroup').is(":checked")) {
        if (OptinGroupName == "") {
            alert("Please enter optin group name.")
            OptinGroupName.focus();
            return false;
        }
    }
    return true;
}
//check group name is already exist
$('#GroupName').on('input', function () {
    var groupName = document.getElementById("GroupName").value;
    $.ajax({
        url: '/Client/Groups/CheckGroupNameAvailability',
        method: 'get',
        data: { groupName: groupName },
        success: function (data) {
            if (data == true && groupName != null) {
                document.getElementById("GroupName-error").innerText = "'" + groupName + "' is already taken. Choose another.";
                $("#saveBtn").prop('disabled', true);
            }
            else if (data == false && groupName == null) {
                document.getElementById("GroupName-error").innerText = "Group name must required.";
                $("#saveBtn").prop('disabled', true);
            }
            else {
                document.getElementById("GroupName-error").innerText = " ";
                $("#saveBtn").prop('disabled', false);
            }
        },
        error: function (error) {
            console.error('Error checking group name:', error);
        }
    });
});
//Edit group data
function EditData(GroupId, GroupName, IsOptinGroup, OptinGroupName) {
    $('#myModel').modal('show');
    $('#modal-title').text('Edit Group');
    var PlaceHolderElement = $('#dvAddEditGroup');
    $('#GroupId').val(GroupId);
    $('#GroupName').val(GroupName);
    if (IsOptinGroup === "True") {
        $('#IsOptinGroup').prop('checked', true);
        $('#divOptinGroupName').show();
        $('#OptinGroupName').val(OptinGroupName);
    } else {
        $('#IsOptinGroup').prop('checked', false);
        $('#divOptinGroupName').hide();
        $('#OptinGroupName').val(OptinGroupName);
    }
    let formData = {
        GroupId: GroupId
    };
    const url = '/Client/Groups/GetGroup';
    $.get(url, formData, function (data) {
        PlaceHolderElement.html(data);
        $('#myModel').modal('show');
    });
}
//Delete group data
function DeleteData(GroupId) {
    Swal.fire({
        title: 'Are you sure?',
        text: 'Do you really want to delete this item?',
        icon: 'warning',
        showCancelButton: true,
        confirmButtonColor: '#d33',
        cancelButtonColor: '#3085d6',
        confirmButtonText: 'Yes, delete it!',
        cancelButtonText: 'Cancel'
    }).then((result) => {
        if (result.isConfirmed) {
            var Url = '/Client/Groups/DeleteGroup';
            $.post(Url, { groupId: GroupId }, function (data) {
                showNotification('success', data.message);
                const grid = new MvcGrid(document.querySelector(".mvc-grid"));
                grid.reload();
            });
        }
    });
}
function ImportGroups(groupId) {
    var importUrl = '/Client/ImportGroup/Index';
    importUrl += '?groupId=' + groupId;
    window.location.href = importUrl;
}
//Manage groups contacts
function ManageContact(groupId) {
    var manageContactUrl = '/Client/ManageContacts/Index';
    manageContactUrl += '?groupId=' + groupId;
    window.location.href = manageContactUrl;
}