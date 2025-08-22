
const btnFilter = document.getElementById('btnFilter');
const btnClear = document.getElementById('btnClear');
const FilterMobileNumber = document.getElementById('FilterMobileNumber');
const FilterCallerId = document.getElementById('FilterCallerId');
const FilterStatus = document.getElementById('FilterStatus');

btnFilter.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    grid.url.searchParams.set("MobileNumber", FilterMobileNumber.value);
    grid.url.searchParams.set("CallerId", FilterCallerId.value);
    grid.url.searchParams.set("Disposition", FilterStatus.value);
    grid.reload();
})
btnClear.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    FilterMobileNumber.value = "";
    FilterCallerId.value = "";
    FilterStatus.value = "";
    grid.url.searchParams.set("MobileNumber", FilterMobileNumber.value);
    grid.url.searchParams.set("CallerId", FilterCallerId.value);
    grid.url.searchParams.set("Disposition", FilterStatus.value);
    grid.reload();
});

$(function () {
    var start = moment().subtract(0, 'days');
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
    grid.url.searchParams.set("fromDate", startDate);
    grid.url.searchParams.set("toDate", endDate);
    grid.reload();
}

function exportData() {
    var url = '/Voice/TTSCDRReport/ExportCDRReport';
    window.location.href = url;
}