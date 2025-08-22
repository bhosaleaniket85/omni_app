
const btnFilter = document.getElementById('btnFilter');
const btnClear = document.getElementById('btnClear');
const FilterChannelNumber = document.getElementById('FilterChannelNumber');
const FilterCallerNumber = document.getElementById('FilterCallerNumber');
const FilterAgentNumber = document.getElementById('FilterAgentNumber');
const FilterCallerCallStatus = document.getElementById('FilterCallerCallStatus');
const FilterAgentCallStatus = document.getElementById('FilterAgentCallStatus');

btnFilter.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    grid.url.searchParams.set("ChannelNumber", FilterChannelNumber.value);
    grid.url.searchParams.set("CallerNumber", FilterCallerNumber.value);
    grid.url.searchParams.set("AgentNumber", FilterAgentNumber.value);
    grid.url.searchParams.set("CallerCallStatus", FilterCallerCallStatus.value);
    grid.url.searchParams.set("AgentCallStatus", FilterAgentCallStatus.value);
    grid.reload();
})

btnClear.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    FilterChannelNumber.value = "";
    FilterCallerNumber.value = "";
    FilterAgentNumber.value = "";
    FilterCallerCallStatus.value = "";
    FilterAgentCallStatus.value = "";
    grid.url.searchParams.set("ChannelNumber", FilterChannelNumber.value);
    grid.url.searchParams.set("CallerNumber", FilterCallerNumber.value);
    grid.url.searchParams.set("AgentNumber", FilterAgentNumber.value);
    grid.url.searchParams.set("CallerCallStatus", FilterCallerCallStatus.value);
    grid.url.searchParams.set("AgentCallStatus", FilterAgentCallStatus.value);
    grid.reload();
});

$(function () {
    var start = moment().subtract(2, 'days');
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

function updateGridData(startDate, endDate) {
    // Encode the date values
    // var startDate = encodeURIComponent(startDate);
    // var endDate = encodeURIComponent(endDate);
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    grid.url.searchParams.set("FromDate", startDate);
    grid.url.searchParams.set("ToDate", endDate);
    grid.reload();
}

function exportData(idType, idValue) {
    if (idValue !== null && idValue !== 0) {
        var startDate = $('#reportrange').data('daterangepicker').startDate.format('YYYY-MM-DD');
        var endDate = $('#reportrange').data('daterangepicker').endDate.format('YYYY-MM-DD');
        var url = `/Voice/ClickToCallCDR/ExportCTCCDRReport?${idType}=${idValue}&Fromdate=${startDate}&Todate=${endDate}`;
        window.location.href = url;
    } else {
        console.error(`${idType} is null or 0. No ID found.`);
    }
}

$('#download_value').click(function () {
    var downloadId = new Array();

    $('.flat-red:checked').each(function () {
        downloadId.push($(this).val());
    });
    if (downloadId.length > 0) {
        var list = downloadId.toString();
        var url = '/Voice/ClickToCallCDR/DownloadMultiplePlayRecordingFile?RequestId=' + list;
        window.open(url, "_blank");
    }
    else {
        alert("Please Select File To Download !!")
    }
});

function GetDownloadLink(data) {
    var Url = '/Voice/ClickToCallCDR/DownloadPlayRecordingFile';
    if (data != null && data != undefined && data != '' && data != ' ') {
        $.post(Url, { id: data }, function (data) {
            if (data) {
                // console.log(data);
            }
        });
    }
}

$("#submit").click(function (event) {
    event.preventDefault(); // Prevent default form submission
    var reminderDate = $("#txtReminderDate").val();
    var reminderTime = $("#txtReminderTime").val();

    var mergedReminderDateTime = "";
    // if (reminderDate && reminderTime) {
    //     mergedReminderDateTime = reminderDate + " " + reminderTime;
    // }

    var formData = new FormData($("#AddOrEditForm")[0]); // Serialize the form data
    // Append the merged date and time to the form data
    formData.append("RemarksReminder", mergedReminderDateTime);

    $.ajax({
        url: '/Voice/ClickToCallCDR/AddRemark',
        type: "POST",
        data: formData,
        processData: false,
        contentType: false,
        success: function (response) {
            $('#mdlAddEditRemark').modal('hide');
        },
        error: function (xhr, status, error) {
            alert("Error: " + error);
        },
        complete: function () {
            location.reload(true);
        }
    });
});

function GetRemarks(id, campaignId, requestId, AgentNumber, CallerNumber, ChannelNumber) {
    // Set hidden field values dynamically
    $("#CDRId").val(id);
    $("#CampaignId").val(campaignId);
    $("#UniqueId").val(requestId);
    $("#AgentNumber").val(AgentNumber);
    $("#CallerNumber").val(CallerNumber);
    $("#ChannelNumber").val(ChannelNumber);

    $('#mdlAddEditRemark').modal('show');
    var url = '/Voice/ClickToCallCDR/GetRemarks';
    var formData = {
        CDRId: id,
        CampaignId: campaignId,
        UniqueId: requestId,
        AgentNumber: AgentNumber,
        CallerNumber: CallerNumber,
        ChannelNumber: ChannelNumber
    };
    $.ajax({
        url: url,
        type: 'GET',
        data: formData,
        success: function (data) {
            if (data && data.length > 0) {
                var remarksTable = '<table class="table table-bordered">' +
                    '<thead>' +
                    '<tr>' +
                    '<th class="">Remarks_Status</th>' +
                    '<th class="">Remarks</th>' +
                    '<th class="">Remarks Date</th>' +
                    '<th class="">Remarks Reminder</th>' +
                    '<th class="">Action</th>' +
                    '</tr>' +
                    '</thead>' +
                    '<tbody>';

                $.each(data, function (index, item) {
                    var formattedDate = '';
                    if (item.remarksDate) {
                        var date = new Date(item.remarksDate);
                        formattedDate = date.toLocaleString();
                    }

                    var formattedReminderDate = '';
                    if (item.remarksReminder) {
                        var reminderDate = new Date(item.remarksReminder);
                        formattedReminderDate = reminderDate.toLocaleString();
                    }

                    var remarksStatus = item.remarksStatus || '';
                    var remarks = item.remarks || '';
                    var remarksInfoId = item.remarksInfoId || '';

                    remarksTable += '<tr>' +
                        '<td>' + remarksStatus + '</td>' +
                        '<td>' + remarks + '</td>' +
                        '<td>' + formattedDate + '</td>' +
                        '<td>' + formattedReminderDate + '</td>' +
                        '<td><button class="btn btn-outline-danger btn-icon delete-btn" data-id="' + remarksInfoId + '"><i class="fa fa-trash-can"></i></button></td>' +
                        '</tr>';
                });

                remarksTable += '</tbody></table>';

                $('#remarksTableContainer').html(remarksTable);

                $('.delete-btn').click(function () {
                    var remarksInfoId = $(this).data('id');
                    if (confirm('Are you sure you want to delete this remark?')) {
                        deleteRemark(remarksInfoId);
                    }
                });
            } else {
                $('#remarksTableContainer').html('<div>No remarks found for the specified ID.</div>');
            }
        },
        error: function (xhr, status, error) {
            console.error("Error occurred:", error);
        }
    });
}
function deleteRemark(remarksInfoId) {
    const deleteUrl = '/Voice/ClickToCallCDR/DeleteRemark';
    $.post(deleteUrl, { remarksInfoId: remarksInfoId }, function (data) {
        var dataArray = data.split('#');
        var messageType = dataArray[0];
        var messageContent = dataArray[1];

        if (messageType === "Success") {
            alert(messageContent);
            location.reload(true);
        } else {
            alert("Failed to delete remark. Reason: " + messageContent);
        }
    });
}