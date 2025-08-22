

    var gdata;
    var smsChart;
    var userChart;
    google.load("visualization", "1", {packages: ["corechart"] });
    google.setOnLoadCallback(BindGatewayData);
    $(document).ready(function () {
        var jsonData = '@Html.Raw(TempData["jsonData"])';
    var jsonGatewayData = '@Html.Raw(TempData["jsonGatawayData"])';
    var jsonUserData = '@Html.Raw(TempData["jsonUserData"])';
    if (jsonData && jsonData.trim() !== "") {
        smsChart = JSON.parse(jsonData);
    BindSMSData();
        }
    if (jsonGatewayData && jsonGatewayData.trim() !== "") {
        gdata = JSON.parse(jsonGatewayData);
    BindGatewayData();
        }
    if (jsonUserData && jsonUserData.trim() !== "") {
        userChart = JSON.parse(jsonUserData);
    BindUserData();
        }
    });

    //It Will search for the user data day wise
    var radioUserButtons = document.getElementsByName('userTimePeriod');
    for (var i = 0; i < radioUserButtons.length; i++) {
        radioUserButtons[i].addEventListener('change', function () {
            var selectedValue = document.querySelector('input[name="userTimePeriod"]:checked').value;
            var url = '/Dashboard/SMSUserDataByDayPeriod?timePeriod=' + selectedValue;
            $.post(url, function (data) {
                SMSUserDataByDays(data);

            }).fail(function (xhr, status, error) {
                console.error("AJAX request failed:", error);
            });
        });
    }
    //It will search for gateway data day wise.
    var radioGatewayButtons = document.getElementsByName('gatewayTimePeriod');
    for (var i = 0; i < radioGatewayButtons.length; i++) {
        radioGatewayButtons[i].addEventListener('change', function () {
            var selectedValue = document.querySelector('input[name="gatewayTimePeriod"]:checked').value;
            var url = '/Dashboard/SMSGatewayDataByDayPeriod?timePeriod=' + selectedValue;
            $.post(url, function (data) {
                SMSGatewayDataByDays(data);

            }).fail(function (xhr, status, error) {
                console.error("AJAX request failed:", error);
            });
        });
    }
    //It will serch for sms data day wise.
    var radioSMSDayButtons = document.getElementsByName('smsTimePeriod');
    for (var i = 0; i < radioSMSDayButtons.length; i++) {
        radioSMSDayButtons[i].addEventListener('change', function () {
            var selectedValue = document.querySelector('input[name="smsTimePeriod"]:checked').value;
            if (selectedValue != "Today" && selectedValue != "Yesterday") {
                $(".labelDays").text("Last " + selectedValue);
            }
            else {
                $(".labelDays").text(selectedValue);
            }

            var url = '/Dashboard/SMSDataByDayPeriod?timePeriod=' + selectedValue;
            $.post(url, function (data) {
                SMSDataByDays(data);

            }).fail(function (xhr, status, error) {
                console.error("AJAX request failed:", error);
            });
        });
    }

    function SMSDataByDays(data) {
        var tbodySMSReport = $('#tbodySMSReport');
    tbodySMSReport.empty();
    smsChart = JSON.parse(data);
    $("#totalDelieverd").text(smsChart.TotalDeliverd);
    $("#totalSentCount").text(smsChart.TotalSent);
    console.log("smsChart.TotalDeliverd: " + smsChart.TotalDeliverd);
    $.each(smsChart.DeliveryStatus, function (key, value) {
        tbodySMSReport.append('<tr>' + '<td>' + value.DeliveryStatus + '</td>' + '<td>' + value.StatusCount + '</td></tr>');
        });

    var data = new google.visualization.DataTable();
    data.addColumn('string', 'DeliveryStatus');
    data.addColumn('number', 'StatusCount');
    $.each(smsChart.DeliveryStatus, function (index, item) {
        data.addRow([item.DeliveryStatus, item.StatusCount]);
        });

    var options = {
        is3D: true,
    width: '100%',
    height: '100%',
    pieHole: 0.4,
    backgroundColor: 'transparent',
    legend: {
        position: 'right',
    textStyle: {color: '#A9A9A9' } // Set the label color to light black
            },
    chartArea: {
        left: "3%",
    top: "10%",
    height: "100%",
    width: "100%",
    backgroundColor: 'transparent'
            }
        };
    var smsChartData = document.getElementById('smsChartData');
    var chart = new google.visualization.PieChart(smsChartData);
    chart.draw(data, options);
    }

    function SMSUserDataByDays(data) {
        var tbodyUserData = $('#tbodyUserData');
    tbodyUserData.empty();
    userChart = JSON.parse(data);
    $.each(userChart, function (index, item) {
        tbodyUserData.append('<tr><td>' + item.UserName + '</td><td>' + item.Count + '</td></tr>');
        });

    var data = new google.visualization.DataTable();
    data.addColumn('string', 'User Name');
    data.addColumn('number', 'Count');
    $.each(userChart, function (index, item) {
        data.addRow([item.UserName, item.Count]);
        });

    var options = {
        pieHole: 0.4,
    width: '100%',
    height: '100%',
    backgroundColor: 'transparent',
    legend: {
        position: 'right',
    textStyle: {color: '#A9A9A9' } // Set the label color to light black
            },
    chartArea: {
        left: "3%",
    top: "10%",
    height: "100%",
    width: "100%",
    backgroundColor: 'transparent'
            }
        };
    var userChartData = document.getElementById('userChartData');
    var chart = new google.visualization.PieChart(userChartData);
    chart.draw(data, options);
    }

    function SMSGatewayDataByDays(data) {
        var tboadyGatewayData = $('#tboadyGatewayData');
    tboadyGatewayData.empty();
    gdata = JSON.parse(data);
    $.each(gdata, function (index, item) {
        tboadyGatewayData.append('<tr><td>' + item.GatewayName + '</td><td>' + item.Count + '</td></tr>');
        });

    var data = new google.visualization.DataTable();
    data.addColumn('string', 'Gateway Name');
    data.addColumn('number', 'Count');
    $.each(gdata, function (index, item) {
        data.addRow([item.GatewayName, item.Count]);
        });

    var options = {
        pieHole: 0.4,
    width: '100%',
    height: '100%',
    backgroundColor: 'transparent',
    legend: {
        position: 'right',
    textStyle: {color: '#A9A9A9' } // Set the label color to light black
            },
    chartArea: {
        left: "3%",
    top: "10%",
    height: "100%",
    width: "100%",
    backgroundColor: 'transparent'
            }
        };
    var gatewayPieData = document.getElementById('gatewayPieData');
    var chart = new google.visualization.PieChart(gatewayPieData);
    chart.draw(data, options);
    }


    function BindUserData() {
        var tbodyUserData = $('#tbodyUserData');
    tbodyUserData.empty();
    $.each(userChart, function (key, value) {
        tbodyUserData.append('<tr>' + '<td>' + value.UserName + '</td>' + '<td>' + value.Count + '</td></tr>');
        });

    var data = new google.visualization.DataTable();
    data.addColumn('string', 'User Name');
    data.addColumn('number', 'Count');
    $.each(userChart, function (index, item) {
        data.addRow([item.UserName, item.Count]);
        });

    var options = {
        pieHole: 0.4,
    width: '100%',
    height: '100%',
    backgroundColor: 'transparent',
    legend: {
        position: 'right',
    textStyle: {color: '#A9A9A9' } // Set the label color to light black
            },
    chartArea: {
        left: "3%",
    top: "10%",
    height: "100%",
    width: "100%",
    backgroundColor: 'transparent'
            }
        };
    var userChartData = document.getElementById('userChartData');
    var chart = new google.visualization.PieChart(userChartData);
    chart.draw(data, options);
    }

    function BindGatewayData() {
        var data = new google.visualization.DataTable();
    data.addColumn('string', 'Gateway Name');
    data.addColumn('number', 'Count');
    $.each(gdata, function (index, item) {
        data.addRow([item.GatewayName, item.Count]);
        });

    var options = {
        curveType: 'function',
    width: '100%',
    height: '100%',

    curveType: 'function',
    backgroundColor: 'transparent',
    legend: {
        position: 'right',
    textStyle: {color: '#A9A9A9' } // Set the label color to light black
            },
    chartArea: {
        left: "3%",
    top: "10%",
    height: "100%",
    width: "100%",
    backgroundColor: 'transparent'
            }
        };
    var gatewayPieData = document.getElementById('gatewayPieData');
    var chart = new google.visualization.PieChart(gatewayPieData);
    chart.draw(data, options);

    var tboadyGatewayData = $('#tboadyGatewayData');
    tboadyGatewayData.empty();
    $.each(gdata, function (key, value) {
        tboadyGatewayData.append('<tr>' + '<td>' + value.GatewayName + '</td>' + '<td>' + value.Count + '</td></tr>');
        });
    }

    function BindSMSData() {
        var tbodySMSReport = $('#tbodySMSReport');
    $(".labelDays").text("Today");
    tbodySMSReport.empty();
    $.each(smsChart, function (key, value) {
        tbodySMSReport.append('<tr>' + '<td>' + value.DeliveryStatus + '</td>' + '<td>' + value.StatusCount + '</td></tr>');
        });

    var data = new google.visualization.DataTable();
    data.addColumn('string', 'DeliveryStatus');
    data.addColumn('number', 'StatusCount');
    $.each(smsChart, function (index, item) {
        data.addRow([item.DeliveryStatus, item.StatusCount]);
        });

    var options = {
        is3D: true,
    width: '100%',
    height: '100%',
    pieHole: 0.4,
    backgroundColor: 'transparent',
    legend: {
        position: 'right',
    textStyle: {color: '#A9A9A9' } // Set the label color to light black
            },
    chartArea: {
        left: "3%",
    top: "10%",
    height: "100%",
    width: "100%",
    backgroundColor: 'transparent'
            }
        };
    var smsChartData = document.getElementById('smsChartData');
    var chart = new google.visualization.PieChart(smsChartData);
    chart.draw(data, options);
    }