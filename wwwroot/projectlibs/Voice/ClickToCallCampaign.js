
const btnCTCFilter = document.getElementById('btnCTCFilter');
const btnCTCClear = document.getElementById('btnCTCClear');
const FilterCTCChannelNumber = document.getElementById('FilterCTCChannelNumber');
const FilterCTCAgentNumber = document.getElementById('FilterCTCAgentNumber');
const FilterCTCUserName = document.getElementById('FilterCTCUserName');

btnCTCFilter.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    grid.url.searchParams.set("ChannelNumber", FilterCTCChannelNumber.value);
    grid.url.searchParams.set("AgentNumber", FilterCTCAgentNumber.value);
    grid.url.searchParams.set("UserName", FilterCTCUserName.value);
    grid.reload();
})

btnCTCClear.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    FilterCTCChannelNumber.value = "";
    FilterCTCAgentNumber.value = "";
    FilterCTCUserName.value = "";
    grid.url.searchParams.set("ChannelNumber", FilterCTCChannelNumber.value);
    grid.url.searchParams.set("AgentNumber", FilterCTCAgentNumber.value);
    grid.url.searchParams.set("UserName", FilterCTCUserName.value);
    grid.reload();
});

$(function () {
    var start = moment().subtract(1, 'days');
    var end = moment();

    function cb(start, end) {
        $('#reportrange span').html(start.format('DD-MMM-YYYY') + ' - ' + end.format('DD-MMM-YYYY'));
        updateGridData(start.format('YYYY-MM-DD'), end.format('YYYY-MM-DD'));
    }

    $('#reportrange').daterangepicker({
        "showDropdowns": true,
        "linkedCalendars": false,
        startDate: start,
        endDate: end,
        ranges: {
            'Today': [moment(), moment()],
            'Yesterday': [moment().subtract(1, 'days'), moment().subtract(1, 'days')],
            'Last 7 Days': [moment().subtract(6, 'days'), moment()],
            'Last 30 Days': [moment().subtract(29, 'days'), moment()],
            'This Month': [moment().startOf('month'), moment().endOf('month')],
            'Last Month': [moment().subtract(1, 'month').startOf('month'), moment().subtract(1, 'month').endOf('month')],
        },
        "cancelClass": "btn-warning",
    }, cb);

    cb(start, end);
    $('#reportrange').on('apply.daterangepicker', function (ev, picker) {
        var selectedOption = $('#reportrange').val();
    });
});

function hidePopUpExtender() {
    var popupEditor = $("#divPopupEditor");
    popupEditor[0].style.display = "none";
}
function updateGridData(startDate, endDate) {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    grid.url.searchParams.set("FromDate", startDate);
    grid.url.searchParams.set("ToDate", endDate);
    grid.reload();
}

function ChangeCampaignStatus(CtcCdrId, actionId) {
    debugger;
    var url = '/Voice/ClickToCallCampaign/UpdateCampaign';
    var dataToBeSent = {
        CtcCdrId: CtcCdrId,
        actionToPerform: actionId
    };
    $.post(url, dataToBeSent, function (response) {
        if (response.success) {
            showNotification('success', response.message);
            const grid = new MvcGrid(document.querySelector(".mvc-grid"));
            grid.reload();
        } else {
            showNotification('danger', response.message);
        }
    }).fail(function () {
        showNotification('danger', 'Error loading campaign report.');
    });

    return false;
}


//function OnDownloadClicked(CtcCdrId) {
//    exportData('CtcCdrId', CtcCdrId);
//}
//function exportData(idType, idValue) {
//    if (idValue !== null && idValue !== 0) {
//        var url = `/Voice/ClickToCallCampaign/ExportCampaignReport?${idType}=${idValue}`;
//        window.location.href = url;
//    } else {
//        console.error(`${idType} is null or 0. No ID found.`);
//    }
//}
function ViewClickToCallReport(id) {
    var url = '/Voice/ClickToCallCampaign/CampaignDetailReport';
    window.location.href = url + '?id=' + id;
    return false;

}
