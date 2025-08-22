btnVoiceFilter.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    grid.url.searchParams.set("CampaignName", FilterVoiceCampaignName.value);
    grid.reload();
})

//clear button
btnVoiceClear.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    FilterVoiceCampaignName.value = "";
    grid.url.searchParams.set("CampaignName", FilterVoiceCampaignName.value);
    grid.reload();
});

function base64Encode(str) {
    return btoa(str);
}

function OnViewClicked(voiceCampaignId) {
    var encryptedId = base64Encode(voiceCampaignId);
    var url = '/Voice/CampaignReport/ViewCampaignIndex?voiceCampaignId=' + encryptedId;
    $.ajax({
        url: url,
        type: 'GET',
        success: function (data) {
            window.location.href = url;
        },
        error: function () {
            alert('Error loading campaign report.');
        }
    });
}

var planTypeMap = {
    1: 'NonDeliveryBase',
    2: 'DeliveryBase'
};

function getPlanType(planId) {
    return planTypeMap[planId] || 'Unknown';
}

// Load Google Charts library
google.charts.load('current', { 'packages': ['corechart'] });
// Function to handle click event for statistics
function OnStatsClicked(id) {
    var tabNew = $('#messagesTableCount');
    var url = '/Voice/CampaignReport/CampaignStatCountByCampaignId?voiceCampaignId=' + id;
    $.get(url)
        .done(function (data) {
            try {
                var chartData = JSON.parse(data);
                tabNew.empty();
                var hasInvalidData = chartData.some(function (item) {
                    return !item.IsValid;
                });

                if (chartData.length === 0 || hasInvalidData) {
                    $('#noDataAlert').show().html('<strong>Stats are not available, soundfilename and soundfileId are not available!</strong>');
                    $('#dvTable').hide();
                } else {
                    $('#noDataAlert').hide();
                    $('#dvTable').show();
                    var callStatusCount = countCallStatuses(chartData);
                    draw3DPieChart(callStatusCount);
                    populateTable(chartData, tabNew);
                }
                $('#mdlAddEditCampaign').modal('show');
            } catch (error) {
                console.error("An error occurred:", error);
            }
        })
        .fail(function (xhr, status, error) {
            console.error(xhr.responseText);
        });
}

// Function to count call status
function countCallStatuses(data) {
    var callStatusCount = {
        "ANSWERED": 0,
        "BUSY": 0,
        "CANCEL": 0,
        "REJECTED": 0,
        "DONTCALL": 0,
        "NOANSWER": 0,
        "PENDING": 0
    };

    data.forEach(function (item) {
        var callStatus = item.CallStatus.toUpperCase();
        if (callStatusCount.hasOwnProperty(callStatus)) {
            callStatusCount[callStatus]++;
        }
    });

    return callStatusCount;
}

function calculatePercentages(callStatusCount) {
    var totalCount = Object.values(callStatusCount).reduce((acc, val) => acc + val, 0);
    var percentages = {};
    Object.keys(callStatusCount).forEach(function (status) {
        percentages[status] = ((callStatusCount[status] / totalCount) * 100) + "%";
    });
    return percentages;
}

function assignColors(callStatusCount) {
    var backgroundColors = {
        "ANSWERED": 'rgba(1, 48, 0)', // Green for ANSWERED
        "BUSY": 'rgba(24,51,197)', // Blue for BUSY
        "CANCEL": getRandomColor(),
        "REJECTED": 'rgba(239,36,21)', // Red for REJECTED
        "DONTCALL": getRandomColor(),
        "NOANSWER": getRandomColor(),
        "PENDING": 'rgba(244,42,27)',
        "TOTAL": 'rgba(202,57,142, 0.5)' // Brown for TOTAL
    };
    return backgroundColors;
}

function draw3DPieChart(callStatusCount) {
    document.getElementById('yourCanvasID').innerHTML = '';
    var chartData = [['Call Status', 'Count']];
    Object.keys(callStatusCount).forEach(function (status) {
        chartData.push([status, callStatusCount[status]]);
    });
    var data = google.visualization.arrayToDataTable(chartData);
    var options = {
        is3D: true,
        colors: ['#4CAF50', '#1833C5', '#FF5722', '#EF2415', '#FFC107', '#FFEB3B', '#F42A1B', '#CA398E'],
        chartArea: { width: '80%', height: '80%' },  backgroundColor: { fill: 'transparent' } // Use this syntax
    };

    var chart = new google.visualization.PieChart(document.getElementById('yourCanvasID'));
    chart.draw(data, options);
}
function populateTable(chartData, tabNew) {
    $.each(chartData, function (index, item) {
        tabNew.append('<tr><td><b>CampaignName</b></td><td>' + item.CampaignName + '</td></tr>');
        tabNew.append('<tr><td><b>Plan ID</b></td><td>' + getPlanType(item.PlanId) + '</td></tr>');
        tabNew.append('<tr><td><b>Before Credits</b></td><td>' + item.BeforeCredits + '</td></tr>');
        tabNew.append('<tr><td><b>Campaign Date</b></td><td>' + item.CampaignDate + '</td></tr>');
        tabNew.append('<tr><td><b>File</b></td><td>' + item.Soundfilename + '</td></tr>');
        var audioElement = '<audio id="audio_' + index + '" controls style="display:none;" onended="audioEnded(' + index + ')">' +
            '<source src="' + item.PlayButtonURL + '" type="audio/wav">' +
            'Your browser does not support the audio element.' +
            '</audio>';
        var playButtonHTML = '<div class="d-flex align-items-center">' +
            '<button id="playButton_' + index + '" class="play-button  rounded-circle" "style="width: 33px !important;" data-audio-id="audio_' + index + '" aria-label="Play audio">' +
            '<i id="playIcon_' + index + '" class="fa fa-play"></i>' +
            '</button>' +
            '<span id="clickMe_' + index + '" class="fs-sm ps-3" style=color:#448c74;><b>Click here</b> to listen the <b>audio</b> file!</span>' +
            '<span " class="fs-sm ps-3" style=color:red;><b>Note :</b> if the <b>audio</b> file is not play ,then <b>file</b> is not <b>available </b></span>' +
            '</div>';
        tabNew.append('<tr><td colspan="2">' + audioElement + playButtonHTML + '</td></tr>');
    });
}
function audioEnded(index) {
    $('#clickMe_' + index).show();
    $('#playButton_' + index).show();
    $('#audio_' + index).hide();
}
$(document).on('click', '.play-button', function () {
    var audioId = $(this).data('audio-id');
    var index = audioId.split('_')[1];
    $('#clickMe_' + index).hide();
    $('#playButton_' + index).hide();
    $('#' + audioId).show();
    var audioElement = $('#' + audioId)[0];
    if (audioElement.paused) {
        audioElement.play();
    } else {
        audioElement.pause();
    }
});

function getRandomColor() {
    var letters = '0123456789ABCDEF';
    var color = '#';
    for (var i = 0; i < 6; i++) {
        color += letters[Math.floor(Math.random() * 16)];
    }
    return 'rgba(' + parseInt(color.substr(1, 2), 16) + ',' + parseInt(color.substr(3, 2), 16) + ',' + parseInt(color.substr(5, 2), 16) + ',0.5)';
}

//Downlad All Report
function OnDownloadClicked(voiceCampaignId) {
    exportData('voiceCampaignId', voiceCampaignId);
}

function exportData(idType, idValue) {
    if (idValue !== null && idValue !== 0) {
        var url = `/Voice/CampaignReport/ExportReport?${idType}=${idValue}`;

        $.ajax({
            url: url,
            type: 'GET',
            success: function (response) {
                if (typeof response === "object" && response.success === false) {
                    showNotification('danger', response.message);
                } else {
                    window.location.href = url;
                    showNotification('success', 'File download started.');
                }
            },
            error: function () {
                showNotification('danger', 'Export failed. Please try again later.');
            }
        });
    } else {
        console.error(`${idType} is null or 0. No ID found.`);
    }
}
//Downlad All Report

//Downlad Pending Report
function OnDownloadPendingClicked(voiceCampaignId) {
    exportPendingData('voiceCampaignId', voiceCampaignId);
}
function exportPendingData(idType, idValue) {
    if (idValue !== null && idValue !== 0) {
        var url = `/Voice/CampaignReport/ExportPendingReport?${idType}=${idValue}`;

        $.ajax({
            url: url,
            type: 'GET',
            success: function (response) {
                if (typeof response === "object" && response.success === false) {
                    showNotification('danger', response.message);
                } else {
                    // Real download
                    window.location.href = url;
                    showNotification('success', 'File download started.');
                }
            },
            error: function () {
                showNotification('danger', 'Export failed. Please try again later.');
            }
        });
    } else {
        console.error(`${idType} is null or 0. No ID found.`);
    }
}
//Downlad Pending Report

function ChangeCampaignStatus(campaignId, actionId) {
    //var url = "@Url.Action("UpdateCampaign", "CampaignReport")";
    var url = '/Voice/CampaignReport/UpdateCampaign';
    var data = { CampaignId: campaignId, actionToPerform: actionId };

    $.post(url, data, function (response) {
        if (response.success) {
            showNotification('success', response.message);
            const grid = new MvcGrid(document.querySelector(".mvc-grid"));
            grid.reload();
        } else {
            showNotification('danger', response.message);
        }
    }).fail(function () {
        showNotification('danger', 'Server error occurred. Please try again later.');
    });

    return false;
}