
function ReScheduleActoinClicked(id, date) {
    debugger;
    // var selectedDate = new Date(date);
    // var localDate = new Date(selectedDate.getTime() - (selectedDate.getTimezoneOffset() * 60000)); // Convert to local time zone
    // var localDateString = localDate.toISOString().split('T')[0];
    // var hours = localDate.getHours().toString().padStart(2, '0');
    // var minutes = localDate.getMinutes().toString().padStart(2, '0');
    // var time = hours + ':' + minutes;

    // $("#txtScheduleDate").val(localDateString);
    // $("#txtScheduleTime").val(time);
    // $("#VoiceCampaignId").val(id);
    // // Show the modal
    // $('#mdlRescheduleVoice').modal('show');
    var selectedDate = new Date(date);
    var date = selectedDate.toISOString().split('T')[0];
    var hours = selectedDate.getHours().toString().padStart(2, '0');
    var minutes = selectedDate.getMinutes().toString().padStart(2, '0');
    var time = hours + ':' + minutes;

    $("#txtScheduleDate").val(date);
    $("#txtScheduleTime").val(time);
    $("#VoiceCampaignId").val(id);
    $('#mdlRescheduleVoice').modal('show');
}
function ReScheduleVoice(e) {
    e.preventDefault();

    var scheduleDate = $('#txtScheduleDate').val();
    var scheduleTime = $('#txtScheduleTime').val();
    var voiceCampaignId = $('#VoiceCampaignId').val();
    var scheduleDateTime = scheduleDate + 'T' + scheduleTime;

    if(scheduleDate === '' || !scheduleTime === ''|| voiceCampaignId === '') {
        showNotification('danger', 'Please fill all required fields.');
        return;
    }


    $.ajax({
        url: '/Voice/VoiceSchedule/VoiceScheduleCampaign',
        type: 'POST',
        data: {
            VoiceCampaignId: voiceCampaignId,
            ScheduleDate: scheduleDateTime
        },
        success: function (response) {
            if (response.success) {
                $('#mdlRescheduleVoice').modal('hide');
                showNotification('success', response.message);
                const grid = new MvcGrid(document.querySelector("#scheduleGridContainer .mvc-grid"));
                grid.reload();
            }
            else
            {
                showNotification('danger', response.message);
            }     
        },
        error: function (xhr, status, error) {
            showNotification('danger', 'Error: ' + error.responseText);
        }
    });
}

function OnDeleteActionClicked(id, userId) {
    Swal.fire({
        title: 'Are you sure?',
        text: 'Do you really want to delete this item?',
        icon: 'warning',
        showCancelButton: true,
        confirmButtonColor: '#d33',
        cancelButtonColor: '#3085d6',
        confirmButtonText: 'Yes, delete it!',
        cancelButtonText: 'Cancel'
    }).then((result) => {
        if (result.isConfirmed) {
            $.ajax({
                type: "POST",
                url: '/Voice/VoiceSchedule/DeleteScheduledVoice',
                data: {
                    VoiceCampaignId: id,
                    UserId: userId
                },
                success: function (data) {
                    showNotification('success', data.message);
                    const grid = new MvcGrid(document.querySelector("#scheduleGridContainer .mvc-grid"));
                    grid.reload();
                },
                error: function (xhr, status, error) {
                    showNotification('danger', 'Error: ' + error.responseText);
                }
            });
        }
    });
}
