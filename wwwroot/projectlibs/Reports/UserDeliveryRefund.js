//set todate based on fromdate
// $('#FromDate').change(function () {
//     var fromDate = new Date($('#FromDate').val());
//     var lastDayOfMonth = new Date(fromDate.getFullYear(), fromDate.getMonth() + 1, 1); // Get last day of selected date
//     var formattedLastDayOfMonth = lastDayOfMonth.toISOString().split('T')[0];
//     $('#ToDate').attr('min', $('#FromDate').val()); // Set min attribute of ToDate to selected FromDate
//     $('#ToDate').attr('max', formattedLastDayOfMonth); // Set max attribute of ToDate to last day of month
// });
// Set the default value for From Date and To Date inputs
var today = new Date().toISOString().split('T')[0];
document.getElementById('FromDate').value = today;
document.getElementById('ToDate').value = today;

//Validate the controls
$('#SearchBtn').click(function () {
    var fromDate = $('#FromDate').val();
    var toDate = $('#ToDate').val();
    // var tableName = $('#TableName').val();
    var smsType = $('#SmsType').val();
    if (!fromDate || !toDate || !smsType) {
        alert("Please select appropriate fields value and then you can able to search.");
        return;
    }
    else {
        const SearchBtn = document.getElementById('SearchBtn');
        const FilterUserName = document.getElementById('UserName');
        const FilterFromDate = document.getElementById('FromDate');
        const FilterToDate = document.getElementById('ToDate');
        // const FilterTableName = document.getElementById('TableName');
        const FilterSmsType = document.getElementById('SmsType');
        SearchBtn.addEventListener('click', e => {
            const grid = new MvcGrid(document.querySelector(".mvc-grid"));
            grid.url.searchParams.set("UserName", FilterUserName.value);
            grid.url.searchParams.set("FromDate", FilterFromDate.value);
            grid.url.searchParams.set("ToDate", FilterToDate.value);
            // grid.url.searchParams.set("TableName", FilterTableName.value);
            grid.url.searchParams.set("SmsType", FilterSmsType.value);
            grid.reload();
        })
    }
});

$(document).ready(function () {
    var checkedRowsData = [];
    $(document).on('change', '.check-item', function () {
        checkedRowsData = [];
        $('.check-item:checked').each(function () {
            var currentCheckbox = $(this);
            var row = currentCheckbox.closest('tr');
            var rowData = {
                UserId: currentCheckbox.attr('ID'),
                SmsType: $('#SmsType').val(),
                DeliveryStatus: row.find('td:eq(1)').text(),   // Get status from the third column (index 2)
                StatusCount: row.find('td:eq(2)').text(),    // Get count from the fourth column (index 3)
            };
            checkedRowsData.push(rowData); // Push the extracted data to the array
        });
        var count = checkedRowsData.length;
        if (count > 0) {
            $('#btnUpdateUserCredit').show();
        } else {
            $('#btnUpdateUserCredit').hide();
        }
        //console.log("Checked rows data:", checkedRowsData);
    });
    $('#UpdateUserCredit').click(function () {
        var userIds = checkedRowsData.map(row => row.UserId);
        var smsTypes = checkedRowsData.map(row => row.SmsType);
        var deliveryStatuses = checkedRowsData.map(row => row.DeliveryStatus);
        var statusCounts = checkedRowsData.map(row => row.StatusCount);
        var formData = {
            userIds: userIds,
            smsType: smsTypes,
            deliveryStatuses: deliveryStatuses,
            statusCounts: statusCounts
        };
        var url = '/Reports/DeliveryBaseUserRefund/UpdateUserCredit';
        $.post(url, formData, function (data) {
            const grid = new MvcGrid(document.querySelector(".mvc-grid"));
            grid.reload();
        }).fail(function (error) {
            alert("Error: " + error);
        }).done(function () {
            location.reload(true);
        });

    });
});