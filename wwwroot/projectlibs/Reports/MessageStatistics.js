const btnFilter = document.getElementById('btnFilter');
const btnClear = document.getElementById('btnClear');
const FilterSenderId = document.getElementById('FilterSenderId');
const getdeliveryStatus = document.getElementById('deliveryStatusField');
const getuserId = document.getElementById('userIdField');
const getfromDate = document.getElementById('fromDateField');
const gettoDate = document.getElementById('toDateField');

btnFilter.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    grid.url.searchParams.set("SenderId", FilterSenderId.value.trim());
    grid.url.searchParams.set("DeliveryStatus", getdeliveryStatus.value);
    grid.url.searchParams.set("userId", getuserId.value);
    grid.url.searchParams.set("fromDate", getfromDate.value);
    grid.url.searchParams.set("toDate", gettoDate.value);
    grid.reload();
})

btnClear.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    FilterSenderId.value = "";
    grid.url.searchParams.set("SenderId", FilterSenderId.value);
    grid.url.searchParams.set("DeliveryStatus", getdeliveryStatus.value);
    grid.url.searchParams.set("userId", getuserId.value);
    grid.url.searchParams.set("fromDate", getfromDate.value);
    grid.url.searchParams.set("toDate", gettoDate.value);
    grid.reload();
});

document.addEventListener('DOMContentLoaded', function () {
    const fromDateInput = document.getElementById('FromDate');
    const toDateInput = document.getElementById('ToDate');

    function validateDateRange() {
        const fromDate = new Date(fromDateInput.value);
        const toDate = new Date(toDateInput.value);

        if (toDate < fromDate) {
            alert("Please enter appropriate date.To Date cannot be earlier than From Date");
            $("#btnStatistics").prop('disabled', true);
            $("#ToDate").val('');
        } else {
            $("#btnStatistics").prop('disabled', false);
        }
    }

    fromDateInput.addEventListener('change', function () {
        if (toDateInput.value) {
            validateDateRange();
        }
    });

    toDateInput.addEventListener('change', function () {
        if (fromDateInput.value) {
            validateDateRange();
        }
    });
});

function DropdownChangeAccordingItem(element) {
    if (element.value == 2) {
        $('#DivUserName').show();
    }
    else {
        $('#DivUserName').hide();
    }
}

// Set the default value for From Date and To Date inputs
var today = new Date();// Get today's date
var todayString = today.toISOString().split('T')[0];
document.getElementById('ToDate').value = todayString;
var lastMonth = new Date(today);
lastMonth.setMonth(today.getMonth() - 1);
// e.g., from March 31 to February 31 (which does not exist)
if (today.getDate() !== lastMonth.getDate()) {
    lastMonth.setDate(0); // set to the last day of the previous month
}
var lastMonthString = lastMonth.toISOString().split('T')[0];
document.getElementById('FromDate').value = lastMonthString;

function showData() {
    event.preventDefault();

    var status = $('#status').val();
    var UserName = $('#UserName').val();
    var FromDate = $('#FromDate').val();
    var ToDate = $('#ToDate').val();
    if (status == 2 && UserName == "") {
        alert("Please enter a user name.");
        // $("#btnStatistics").prop('disabled', true);
        return;
    }
    else {
        $('#spinner').show();
        $('#label').hide();
        $('#LoadHide').hide();

        var url = '/Reports/MessageStatistics/Statistics';
        let formData = {
            FromDate: FromDate,
            ToDate: ToDate,
            UserName: UserName
        };
        $.post(url, formData, function (data) {
            if (data.error) {
                alert("Error " + data.error); // Show error message
            } else {
                BindChartData(data); // Pass data to the BindChartData function
            }
        }).fail(function (error, data) {
            alert("Error " + data.error);
        }).always(function () {
            // Hide spinner when request is complete
            $('#spinner').hide();
            $('#label').show();
            $('#LoadHide').show();

        });
    }
}

google.load("visualization", "1", { packages: ["corechart"] });
function BindChartData(data) {
    var pendingCount = data.pendingMessages[0];
    var sentCount = data.sentMessages[0];
    var pendingOnRouteArray = data.pendingOnRoute;
    var pendingOnUserArray = data.pendingOnUser;
    var deliveryStatusArray = data.getDeliverdStatus;

    // Create data table
    var dataTable = new google.visualization.DataTable();
    dataTable.addColumn('string', 'Status');
    dataTable.addColumn('number', 'Count');
    dataTable.addRow(['Pending', Number(pendingCount)]);
    dataTable.addRow(['Sent', Number(sentCount)]);
    // Set chart options
    var options = {
        // pie: 0.4, // creates the doughnut shape with a hole in the center (0 to 1)
        is3D: true,
        chartArea: {
            left: "6%",
            top: "10%",
            height: "100%",
            width: "100%"
        },
        backgroundColor: 'transparent',
        colors: ['#36a2eb', '#ff6384'],
        sliceVisibilityThreshold: 0 // all slices should be visible regardless of their size.
    };
    var ChartData = document.getElementById('ChartData'); // Get the chart container element
    if (pendingCount == null && sentCount == null || pendingCount == undefined && sentCount == undefined ||
        pendingCount === 0 && sentCount === 0) {
        ChartData.innerHTML = '<div class="p-5 text-center text-danger-emphasis text-decoration-underline"><i class="fa-solid fa-circle-exclamation mt-1"></i> No efficient value for render the chart</div>'; // Display a message
    } else {
        var chart = new google.visualization.PieChart(ChartData);// Create a pie chart
        chart.draw(dataTable, options);   // Draw the chart

        // //Add event listener for slice selection
        google.visualization.events.addListener(chart, 'select', function () {
            var selectedItem = chart.getSelection()[0];
            if (selectedItem) {
                var status = dataTable.getValue(selectedItem.row, 0);
                var count = dataTable.getValue(selectedItem.row, 1);
                // Clear previous highlights
                $('table').find('td').css('font-weight', 'normal');
                // Highlight selected status and count in tables
                $('table td').each(function () {
                    var cellText = $(this).text();
                    if (cellText === status || cellText === count.toString()) {
                        $(this).css('font-weight', 'bold');
                    }
                });
            }
        });
    }

    // Generate HTML for the status count table
    var tableHTML = '<table class="table"><thead><tr><th class="bg-secondary">Message Status</th><th class="bg-secondary">Count</th></tr></thead><tbody>';
    // Loop through each row in the data table
    for (var i = 0; i < dataTable.getNumberOfRows(); i++) {
        var status = dataTable.getValue(i, 0);
        var count = dataTable.getValue(i, 1);
        tableHTML += '<tr><td>' + status + '</td><td>' + count + '</td></tr>';
    }
    tableHTML += '</tbody></table>';
    $('#dataTableContainer').html(tableHTML);

    pendingOnRouteTable(pendingOnRouteArray, data.routeName);
    pendingOnUserTable(pendingOnUserArray, data.userName);
    deliveryStatusInfoTable(deliveryStatusArray);
}

function pendingOnRouteTable(pendingOnRouteArray, routesName) {
    var tableHTML = '<table class="table table-sm" style="caption-side:top;"><caption style="text-align:left;"><h4 class="badge text-bg-info rounded-1">Pending on Route</h4></caption><thead><tr><th class="bg-secondary">Route</th><th class="bg-secondary">Count</th></tr></thead><tbody>';
    if (pendingOnRouteArray.length == 0) {
        tableHTML += '<tr><td colspan="2"><center> No data found </center></td></tr>';
    }
    else {
        for (var i = 0; i < pendingOnRouteArray.length; i++) {
            //tableHTML += '<tr><td>' + pendingOnRouteArray[i].routeId + '</td><td>' + pendingOnRouteArray[i].pendingOnRouteCount + '</td></tr>';
            tableHTML += '<tr><td>' + routesName[i] + '</td><td>' + pendingOnRouteArray[i].pendingOnRouteCount + '</td></tr>';
        }
    }
    tableHTML += '</tbody></table>';
    $('#pendingOnRouteContainer').html(tableHTML);
}

function pendingOnUserTable(pendingOnUserArray, usersName) {
    var tableHTML = '<table class="table table-sm " style="caption-side:top;"><caption style="text-align:left;"><h4  class="badge text-bg-info rounded-1">Pending on User</h4></caption><thead><tr><th class="bg-secondary">User</th><th class="bg-secondary">Count</th></tr></thead><tbody>';
    if (pendingOnUserArray.length == 0) {
        tableHTML += '<tr><td colspan="2"><center> No data found </center></td></tr>';
    }
    else {
        for (var i = 0; i < pendingOnUserArray.length; i++) {
            //tableHTML += '<tr><td>' + pendingOnUserArray[i].userId + '</td><td>' + pendingOnUserArray[i].pendingOnUserCount + '</td></tr>';
            tableHTML += '<tr><td>' + usersName[i] + '</td><td>' + pendingOnUserArray[i].pendingOnUserCount + '</td></tr>';
        }
    }
    tableHTML += '</tbody></table>';
    $('#pendingOnUserContainer').html(tableHTML);
}

function deliveryStatusInfoTable(deliveryStatusArray) {
    var tableHTML = '<table class="table table-sm" style="caption-side:top;"><caption style="text-align:left;"><h4  class="badge text-bg-info rounded-1">Delievry Status Info</h4></caption><thead><tr><th class="bg-secondary">Status</th><th class="bg-secondary">Count</th><th class="bg-secondary">Action</th></tr></thead><tbody>';
    if (deliveryStatusArray.length == 0) {
        tableHTML += '<tr><td colspan="3"><center> No data found </center></td></tr>';
    }
    else {
        for (var i = 0; i < deliveryStatusArray.length; i++) {
            var userId = deliveryStatusArray[i].userId;
            var deliveryStatus = deliveryStatusArray[i].deliveryStatus;
            var statusCount = deliveryStatusArray[i].statusCount;
            var fromDate = deliveryStatusArray[i].fromDate.split(' ')[0];
            var toDate = deliveryStatusArray[i].toDate.split(' ')[0];
            // tableHTML += '<tr><td>' + deliveryStatus + '</td><td>' + statusCount + '</td><td><a class="badge text-white bg-info rounded-1" href="#" onclick="return ViewReportByStatus(\'' + deliveryStatus + '\', ' + userId + ', \'' + fromDate + '\', \'' + toDate + '\');">View</a></td></tr>';
            tableHTML += '<tr><td>' + deliveryStatus + '</td><td>' + statusCount + '</td><td><a class="badge text-white bg-info rounded-1" href="#" data-bs-toggle="modal" data-bs-target="#UsersReport" onclick="showModal(\'' + deliveryStatus + '\', ' + userId + ', \'' + fromDate + '\', \'' + toDate + '\'); return false;">View</a></td></tr>';
        }
    }
    tableHTML += '</tbody></table>';
    $('#deliveryStatusInfoContainer').html(tableHTML);
}

function showModal(deliveryStatus, userId, fromDate, toDate) {
    $('#UsersReport').modal('show');
    var encodedUserId = btoa(userId.toString());
    var reportUrl = '/Reports/MessageStatistics/GetUserMessageList?DeliveryStatus=' + deliveryStatus +
        '&userId=' + userId +
        '&fromDate=' + fromDate +
        '&toDate=' + toDate;
    $('#divGridContent').load(reportUrl);
    //Store value in hidden field
    $('#deliveryStatusField').val(deliveryStatus);
    $('#userIdField').val(userId);
    $('#fromDateField').val(fromDate);
    $('#toDateField').val(toDate);
}

//For refrence
// function ViewReportByStatus(deliveryStatus, userId, fromDate, toDate) {
//     var encodedUserId = btoa(userId.toString());
//     window.open('/Reports/MessageStatistics/UsersSentMessagesReport?deliveryStatus=' + deliveryStatus + '&userId=' + encodedUserId + '&fromDate=' + fromDate + '&toDate=' + toDate, '', 'width=1045,height=600,scrollbars=yes');
//     return false;
// }