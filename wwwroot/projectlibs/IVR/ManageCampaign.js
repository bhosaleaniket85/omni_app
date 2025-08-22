
const btnIVRFilter = document.getElementById('btnIVRFilter');
const btnIVRClear = document.getElementById('btnIVRClear');
const FilterIVRUserName = document.getElementById('FilterIVRUserName');
const FilterIVRChannelNumber = document.getElementById('FilterIVRChannelNumber');
const FilterIVRCampaignName = document.getElementById('FilterIVRCampaignName');
const FilterIVRMobileNumber = document.getElementById('FilterIVRMobileNumber');

btnIVRFilter.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector("#balanceGridContainer .mvc-grid"));
    grid.url.searchParams.set("UserName", FilterIVRUserName.value);
    grid.url.searchParams.set("ChannelNumber", FilterIVRChannelNumber.value);
    grid.url.searchParams.set("CampaignName", FilterIVRCampaignName.value);
    grid.url.searchParams.set("MobileNumber", FilterIVRMobileNumber.value);
    grid.reload();
});

btnIVRClear.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector("#balanceGridContainer .mvc-grid"));
    FilterIVRUserName.value = "";
    FilterIVRChannelNumber.value = "";
    FilterIVRCampaignName.value = "";
    FilterIVRMobileNumber.value = "";
    grid.url.searchParams.set("UserName", FilterIVRUserName.value);
    grid.url.searchParams.set("ChannelNumber", FilterIVRChannelNumber.value);
    grid.url.searchParams.set("CampaignName", FilterIVRCampaignName.value);
    grid.url.searchParams.set("MobileNumber", FilterIVRMobileNumber.value);
    grid.reload();
});

$("#CampaignDetailModal").click(function () {
    const campaignName = $("#CampaignName").val();
    $.ajax({
        url: '/IVR/ManageCampaign/GetExpiryCampaignDetail',
        type: "POST",
        data: { name: campaignName },
        success: function (response) {
            if (response.success !== false) {
                $("#mdlCampaignDetails .modal-body").html(response);
                //$("#mdlCampaignDetails").modal('show');                   
            } else {
                location.reload(true);
            }
        },
        error: function () {
            alert("An error occurred while retrieving campaign details.");
        }
    });
});

$(document).ready(function () {
    OnGetReportClicked();
});

function OnGetReportClicked() {
    var noofDays = $("#Days").val();
    var days = noofDays === "" ? 10 : noofDays;
    $('#dbNoofDays').html(days);
    $('#dbB4NoofDays').html(days);

    $.ajax({
        url: '/IVR/ManageCampaign/GetExpiryCampaigns',
        type: "POST",
        data: { days: days },
        success: function (response) {
            $('#gridContainer').html(response);
        },
        error: function (xhr, status, error) {
            alert("Error: " + error);
        }
    });

    $.ajax({
        url: '/IVR/ManageCampaign/GetBeforeExpiryCampaigns',
        type: "POST",
        data: { days: days },
        success: function (response) {
            $('#gridContainerBefore').html(response);
        },
        error: function (xhr, status, error) {
            alert("Error: " + error);
        }
    });
}

function ChangeEnableStatus() {
    var campaignId = document.getElementById('CampaignId').value;
    var Url = '/IVR/ManageCampaign/EnableStatus';
    $.post(Url, { CampaignId: campaignId }, function (data) {
        if (data.success) {
            location.reload();
        }
        else {
            location.reload();
        }
    });
}

function ChangeDisableStatus() {
    var campaignId = document.getElementById('CampaignId').value;
    var Url = '/IVR/ManageCampaign/DisableStatus';
    $.post(Url, { CampaignId: campaignId }, function (data) {
        if (data.success) {
            location.reload();
        }
        else {
            location.reload();
        }
    });
}

function DeleteIVRCampaign() {
    var id = document.getElementById('CampaignId').value;
    if (id != 0) {
        confirm('Are you sure you want to delete the Campaign?');
    }
    $.ajax({
        type: "POST",
        url: '/IVR/ManageCampaign/DeleteIVRCampaign',
        data: { campaignId: id },
        success: function (data) {
            const grid = new MvcGrid(document.querySelector(".mvc-grid"));
            grid.reload();
        },
        error: function (xhr, status, error) {
            alert("Error: " + error);
        },
        complete: function () {
            location.reload(true);
        }
    });
}

function SentMail(UserId, ChannelNumber, EndDate) {
    var Url = '/IVR/ManageCampaign/SentMail';
    $.post(Url, { UserId: UserId, ChannelNumber: ChannelNumber, EndDate: EndDate }, function (data) {
        if (data.success) {
            location.reload();
        }
        else {
            location.reload();
        }
    });
}

