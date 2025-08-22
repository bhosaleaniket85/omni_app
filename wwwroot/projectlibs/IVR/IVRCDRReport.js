
function GetDownloadLink(data) {
    var Url = '/IVR/IVRCDRReport/DownloadPlayRecordingFile';
    if (data != null && data != undefined && data != '' && data != ' ') {
        $.post(Url, { id: data }, function (data) {
            if (data) {
                console.log(data);
            }
        });
    }
}

const btnFilter = document.getElementById('btnFilter');
const btnClear = document.getElementById('btnClear');
const FilterIVRChannel = document.getElementById('FilterIVRChannel');
const FilterCaller = document.getElementById('FilterCaller');
const FilterDestination = document.getElementById('FilterDestination');
const FilterDisposition = document.getElementById('FilterDisposition');

btnFilter.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    grid.url.searchParams.set("IVRChannel", FilterIVRChannel.value);
    grid.url.searchParams.set("Caller", FilterCaller.value);
    grid.url.searchParams.set("Destination", FilterDestination.value);
    grid.url.searchParams.set("Disposition", FilterDisposition.value);
    grid.reload();
})

btnClear.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    FilterIVRChannel.value = "";
    FilterCaller.value = "";
    FilterDestination.value = "";
    FilterDisposition.value = "";
    grid.url.searchParams.set("IVRChannel", FilterIVRChannel.value);
    grid.url.searchParams.set("Caller", FilterCaller.value);
    grid.url.searchParams.set("Destination", FilterDestination.value);
    grid.url.searchParams.set("Disposition", FilterDisposition.value);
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

function hidePopUpExtender() {
    var popupEditor = $("#divPopupEditor");
    popupEditor[0].style.display = "none";
}
function updateGridData(startDate, endDate) {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    grid.url.searchParams.set("FromDate", startDate);
    grid.url.searchParams.set("ToDate", endDate);
    grid.reload();
}

function exportData(idType, idValue) {
    if (idValue !== null && idValue !== 0) {
        var startDate = $('#reportrange').data('daterangepicker').startDate.format('YYYY-MM-DD');
        var endDate = $('#reportrange').data('daterangepicker').endDate.format('YYYY-MM-DD');
        var url = `/IVR/IVRCDRReport/ExportIVRCDRReport?${idType}=${idValue}&Fromdate=${startDate}&Todate=${endDate}`;
        window.location.href = url;
    } else {
        console.error(`${idType} is null or 0. No ID found.`);
    }
}

function BlockNumber(number) {
    debugger;
    var confirmation = confirm("Are you sure to block this " + number + " number?");
    if (confirmation) {
        var Url = '/IVR/IVRCDRReport/BlockNumber';
        $.post(Url, { number: number }, function (data) {         
            if (!data.isBlocked) {
                // Update icon color to green if the number was not already blocked
                $('#BlockThisNumber-' + number).css('color', 'green');
                alert(data.message);
                // updateGridData(start.format('YYYY-MM-DD'), end.format('YYYY-MM-DD'));
                location.reload(true);
            }
            else {        
                $('#BlockThisNumber-' + number).css('color', 'red');
                alert(data.message);
            }
        });
    }
}
function GetRemarks(CDRId, CampaignId, UniqueId, Destination, Caller, IVRChannel) {
    // Set hidden field values dynamically
    $("#CDRId").val(CDRId);
    $("#CampaignId").val(CampaignId);
    $("#UniqueId").val(UniqueId);
    $("#AgentNumber").val(Destination);
    $("#CallerNumber").val(Caller);
    $("#ChannelNumber").val(IVRChannel);

    $('#mdlAddEditRemark').modal('show');
    var url = '/IVR/IVRCDRReport/GetRemarks';
    var formData = {
        CDRId: CDRId,
        CampaignId: CampaignId,
        UniqueId: UniqueId,
        AgentNumber: Destination,
        CallerNumber: Caller,
        ChannelNumber: IVRChannel,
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
                    // Check if RemarksDate and RemarksReminder exist and are not null or undefined
                    if (item.remarksDate) {
                        // Parse Remarks Date as a JavaScript Date object
                        var date = new Date(item.remarksDate);
                        // Format the date as desired
                        formattedDate = date.toLocaleString();
                    }

                    var formattedReminderDate = '';
                    if (item.remarksReminder) {
                        // Parse Remarks Reminder as a JavaScript Date object
                        var reminderDate = new Date(item.remarksReminder);
                        // Format the date as desired
                        formattedReminderDate = reminderDate.toLocaleString();
                    }

                    // Check for undefined or null values
                    var remarksStatus = item.remarksStatus || '';
                    var remarks = item.remarks || '';
                    var remarksInfoId = item.remarksInfoId || '';

                    // Append data to table row
                    remarksTable += '<tr>' +
                        '<td>' + remarksStatus + '</td>' +
                        '<td>' + remarks + '</td>' +
                        '<td>' + formattedDate + '</td>' +
                        '<td>' + formattedReminderDate + '</td>' +
                        '<td><button class="btn btn-outline-danger btn-icon delete-btn" data-id="' + remarksInfoId + '"><i class="fa fa-trash-can"></i></button></td>' +
                        '</tr>';
                });

                remarksTable += '</tbody></table>';

                // Set the table HTML
                $('#remarksTableContainer').html(remarksTable);

                // Attach click event to delete buttons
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
    var deleteUrl = '/IVR/IVRCDRReport/DeleteRemark';
    $.post(deleteUrl, { RemarksInfoId: remarksInfoId }, function (data) {
        var dataArray = data.split('#'); // Split the returned message
        var messageType = dataArray[0]; // Extract message type
        var messageContent = dataArray[1]; // Extract message content

        // Set required attribute to false
        document.getElementById('RemarksStatus').required = false;

        if (messageType === "Success") {
            alert(messageContent);
            location.reload(true);
            // Reload the remarks table after deleting the remark
            //var CDRId = $("#CDRId").val();
            //var campaignId = $("#CampaignId").val();
            //var uniqueId = $("#UniqueId").val();
            //var agentNumber = $("#Destination").val();
            //var callerNumber = $("#Caller").val();
            //var channelNumber = $("#IVRChannel").val();
            //GetRemarks(CDRId, campaignId, uniqueId, agentNumber, callerNumber, channelNumber)
        } else {
            alert("Failed to delete remark. Reason: " + messageContent);
        }
    });
}

$("#submit").click(function (event) {
    event.preventDefault(); // Prevent default form submission
    // Extract date and time values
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
        url: '/IVR/IVRCDRReport/AddRemark',
        type: "POST",
        data: formData,
        processData: false, // Prevent jQuery from automatically transforming the data into a query string
        contentType: false, // Set to false to tell jQuery not to set any content type header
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

$('#download_value').click(function () {
    var downloadId = new Array();

    $('.flat-red:checked').each(function () {
        downloadId.push($(this).val());
    });
    if (downloadId.length > 0) {
        var list = downloadId.toString();
        var url = "/IVR/IVRCDRReport/DownloadMultiplePlayRecordingFile?CallRecordingFileId=" + list;
        window.open(url, "_blank");
    }
    else {
        alert("Please Select File To Download !!")
    }
});
