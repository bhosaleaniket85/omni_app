btnFilter.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    grid.url.searchParams.set("FromUser", FilterFromUser.value);
    grid.url.searchParams.set("ToUser", FilterToUser.value);
    grid.url.searchParams.set("Datetime", FilterDateTime.value);
    grid.reload();
})
//filter button

//clear button
btnClear.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    FilterFromUser.value = "";
    FilterToUser.value = "";
    FilterDateTime.value = "";

    grid.url.searchParams.set("FromUser", FilterFromUser.value);
    grid.url.searchParams.set("ToUser", FilterToUser.value);
    grid.url.searchParams.set("Datetime", FilterDateTime.value);
    grid.reload();
});
//clear button

$(function () {
    var start = moment().subtract(2, 'days');
    var end = moment();

    function cb(start, end) {
        $('#reportrange span').html(start.format('DD-MM-YYYY') + ' - ' + end.format('DD-MM-YYYY'));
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
        "cancelClass": "btn-info",
    }, cb);

    updateGridData(start.format('YYYY-MM-DD'), end.format('YYYY-MM-DD'));

    $('#reportrange').on('apply.daterangepicker', function (ev, picker) {
        var selectedOption = $('#reportrange').val();
    });

});

function updateGridData(startDate, endDate, selectedOption) {
    // Encode the date values
    startDate = encodeURIComponent(startDate);
    endDate = encodeURIComponent(endDate);
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    grid.url.searchParams.set("startDate", startDate);
    grid.url.searchParams.set("endDate", endDate);
    grid.reload();
}

