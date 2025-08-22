
// Filter button click
$(document).on('click', '#btnVoiceFilter', function () {
    const FilterParentUsername = $('#FilterParentUsername').val();
    const FilterUsername = $('#FilterUsername').val();

    const grid = new MvcGrid(document.querySelector("#voiceTraffic .mvc-grid"));
    grid.url.searchParams.set("ParentUserName", FilterParentUsername);
    grid.url.searchParams.set("UserName", FilterUsername);
    grid.reload();
});

// Clear button click
$(document).on('click', '#btnVoiceClear', function () {
    $('#FilterParentUsername').val('');
    $('#FilterUsername').val('');

    const grid = new MvcGrid(document.querySelector("#voiceTraffic .mvc-grid"));
    grid.url.searchParams.set("ParentUserName", '');
    grid.url.searchParams.set("UserName", '');
    grid.reload();
});

function OnDisplayDataClicked(UserId) {
    debugger;
    var SDate = $('#hiddenSDate').val();
    var EDate = $('#hiddenEDate').val();
    var formData = {
        userId: UserId,
        startDate: SDate,
        endDate: EDate
    };
    var url ='/Voice/VoiceSystemTraffic/DisplayData'
    $.post(url, formData, function (data) {
        debugger;
        $('#dvVoiceData').html(data);
        $('#DataModal').modal('show');
    }).fail(function (error) {
        alert("Error: " + error.responseText);
    });
}

function initDateRangePicker() {
    if (!$('#reportrange').length || $('#reportrange').data('daterangepicker')) {
        return; // Already initialized or element not present
    }

    const start = moment().subtract(2, 'days');
    const end = moment();

    function cb(start, end) {
        $('#reportrange span').html(start.format('DD-MMM-YYYY') + ' - ' + end.format('DD-MMM-YYYY'));
        startDate = start.format('YYYY-MM-DD');
        endDate = end.format('YYYY-MM-DD');
        updateGridData(startDate, endDate);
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
        "cancelClass": "btn-warning"
    }, cb);

    cb(start, end); // Set initial values

    $('#reportrange').on('apply.daterangepicker', function (ev, picker) {
        updateGridData(picker.startDate.format('YYYY-MM-DD'), picker.endDate.format('YYYY-MM-DD'));
    });
}
function updateGridData(startDate, endDate, selectedOption) {

    // Encode the date values
    startDate = encodeURIComponent(startDate);
    endDate = encodeURIComponent(endDate);
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    grid.url.searchParams.set("startDate", startDate);
    grid.url.searchParams.set("endDate", endDate);
    grid.reload();
    $('#hiddenSDate').val(startDate);
    $('#hiddenEDate').val(endDate);
}
