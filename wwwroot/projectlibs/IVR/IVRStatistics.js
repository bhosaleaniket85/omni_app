
function OnSearchClicked() {
    var FromDate = $('#FromDate').val();
    var ToDate = $('#ToDate').val();
    var username = $('#UserName').val();

    // If "Select All" is selected (i.e., username is empty), pass null to the controller
    if (username === "") {
        username = null;
    }

    if (FromDate !== '' && ToDate !== '') {
        $.ajax({
            url: '/IVR/IVRStatistics/Search',
            type: 'POST',
            data: {
                FromDate: FromDate,
                ToDate: ToDate,
                UserName: username
            },
            success: function (response) {
                // Check if the response is a JSON object
                if (typeof response === 'object' && response !== null) {
                    if (!response.success) {
                        $('#toastData').text(response.message);
                        $('.toast').toast('show');
                    }
                } else {
                    // Update the dropdown list with the new data
                    $('#campaignList').html(response);
                }
            },
            error: function (xhr, status, error) {
                console.error(error);
                $('#toastData').text("An error occurred while processing your request.");
                $('.toast').toast('show');
            }
        });
    } else {
        $('#toastData').text("Please fill in all fields.");
        $('.toast').toast('show');
    }
}
function onIVRChannelChange() {
    var selectedIVRChannel = $('#IVRChannel').val();
    var fromDate = $('#FromDate').val();
    var toDate = $('#ToDate').val();
    var username = $('#UserName').val();

    // If "Select All" is selected (i.e., username is empty), pass null to the controller
    if (username === "") {
        username = null;
    }

    if (selectedIVRChannel !== '' && fromDate !== '' && toDate !== '' && username !== '') {
        $.ajax({
            url: '/IVR/IVRStatistics/GetStatisticsData',
            type: 'POST',
            data: {
                IVRChannel: selectedIVRChannel,
                FromDate: fromDate,
                ToDate: toDate,
                UserName: username
            },
            success: function (response) {
                $('#resultsContainer').html(response);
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

$(document).ready(function () {
    initializeIVRStatisticsChart(counts);
});

function initializeIVRStatisticsChart(counts) {
    google.charts.load('current', {
        'packages': ['corechart']
    });

    google.charts.setOnLoadCallback(function () {
        drawChart(counts);
    });
}

function drawChart(counts) {
    var data = google.visualization.arrayToDataTable([
        ['Status', 'Count'],
        ['Answer', counts.answerCount],
        ['Busy', counts.busyCount],
        ['Cancel', counts.cancelCount],
        ['Pending', counts.pendingCount],
        ['No Answer', counts.noanswerCount],
        ['Rejected', counts.rejectedCount],
        ['Congestion', counts.congestionCount],
        ['Dialed', counts.dialedCount],
        ['A-Answered', counts.aAnsweredCount],
        ['Blacklisted', counts.blacklistedCount],
        ['Abandon', counts.abandonCount]
    ]);

    var options = {
        title: 'IVR Statistics',
        pieHole: 0.5,
        colors: [
            '#008000', '#00FFFF', '#FF0000', '#FFA07A', '#FFA500',
            '#800080', '#808080', '#FFC0CB', '#008080', '#4B0082', '#D2691E'
        ],
        pieSliceText: 'none',
        legend: 'none',
        chartArea: { width: '100%', height: '100%' },
    };

    var chart = new google.visualization.PieChart(document.getElementById('IVRStatisticsChart'));
    chart.draw(data, options);
}
