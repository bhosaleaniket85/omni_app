
$('.select2').select2(); // For Drpodown Searchable

const btnFilter = document.getElementById('btnFilter');
const btnClear = document.getElementById('btnClear');
const FilterAgentNumber = document.getElementById('FilterAgentNumber');
const FilterCallerNumber = document.getElementById('FilterCallerNumber');
const FilterRemarks = document.getElementById('FilterRemarks');

btnFilter.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    const userId = $('#UserId').val(); // Get the UserId from the dropdown
    const fromDate = $('#FromDate').val(); // Get the FromDate from the input field
    const toDate = $('#ToDate').val(); // Get the ToDate from the input field

    // Set the URL parameters
    grid.url.searchParams.set("UserId", userId);
    grid.url.searchParams.set("FromDate", fromDate);
    grid.url.searchParams.set("ToDate", toDate);

    // Set the filter parameters
    grid.url.searchParams.set("AgentNumber", FilterAgentNumber.value);
    grid.url.searchParams.set("CallerNumber", FilterCallerNumber.value);
    grid.url.searchParams.set("Remarks", FilterRemarks.value);
    grid.reload();
});

btnClear.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    const userId = $('#UserId').val(); // Get the UserId from the dropdown
    const fromDate = $('#FromDate').val(); // Get the FromDate from the input field
    const toDate = $('#ToDate').val(); // Get the ToDate from the input field

    FilterAgentNumber.value = "";
    FilterCallerNumber.value = "";

    grid.url.searchParams.set("UserId", userId);
    grid.url.searchParams.set("FromDate", fromDate);
    grid.url.searchParams.set("ToDate", toDate);
    grid.url.searchParams.set("AgentNumber", FilterAgentNumber.value);
    grid.url.searchParams.set("CallerNumber", FilterCallerNumber.value);
    grid.url.searchParams.set("Remarks", FilterRemarks.value);
    grid.reload();
});

function GetReportDetails() {
    var FromDate = $('#FromDate').val();
    var ToDate = $('#ToDate').val();
    var userId = $('#UserId').val();

    var AgentNumber = $('#FilterAgentNumber').val();
    var CallerNumber = $('#FilterCallerNumber').val();
    var Remarks = $('#FilterRemarks').val();

    if (FromDate !== '' && ToDate !== '' && userId !== '') {
        $.ajax({
            url: '/Voice/FollowupRemarkReport/GetFollowUpRemarkReport',
            type: 'POST',
            data: {
                FromDate: FromDate,
                ToDate: ToDate,
                UserId: userId,
                AgentNumber: AgentNumber,
                CallerNumber: CallerNumber,
                Remarks: Remarks
            },
            success: function (response) {
                $('#gridContainer').html(response);
            },
            error: function (xhr, status, error) {
                console.error(error);
            }
        });
    } else {
        $('#toastData').text("Please fill in all fields.");
        $('.toast').toast('show');
    }
}

function exportData(idType, idValue) {
    var userId = $('#UserId').val();
    //var FromDate = $('#FromDate').val().FromDate.format('YYYY-MM-DD');
    var FromDate = $('#FromDate').val();
    // var ToDate = $('#ToDate').val().ToDate.format('YYYY-MM-DD');
    var ToDate = $('#ToDate').val();
    if (idValue !== null && idValue !== 0) {
        var url = `/Voice/FollowupRemarkReport/ExportRemarkReport?${idType}=${idValue}&Fromdate=${FromDate}&Todate=${ToDate}&UserId=${userId}`;
        window.location.href = url;
    } else {
        console.error(`${idType} is null or 0. No ID found.`);
    }
}