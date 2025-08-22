//For the tab change
$(document).ready(function () {
    $('#myTab a').on('click', function (e) {
        e.preventDefault();
        $(this).tab('show');
    })
    $('#myTab li:first-child a').tab('show'); // Select first tab

    DisplayOption();

    $('#plusBtn').click(function () {
        debugger;
        $('#myProfileModal').modal('show');
        // $("#imageDiv").toggle();
    });
});

$('#Usersettings_IpValidateForLogin').change(function () {
    var IpValidateForLogin = $('#Usersettings_IpValidateForLogin').is(':checked') ? 1 : 0;
    $("#iPValidationDiv").toggle();
});
$('#SmsUsersettings_WebPushDeliveryEnabled').change(function () {
    var tet = $('#SmsUsersettings_WebPushDeliveryEnabled').is(':checked') ? 1 : 0;
    $("#webPushUrlDiv").toggle();
});

function DisplayOption() {
    if ($('#Usersettings_IpValidateForLogin').is(':checked')) {
        $('#Usersettings_IpValidateForLogin').prop('checked', true);
        $("#iPValidationDiv").show();
    }
    else {
        $("#iPValidationDiv").hide();
        $('#Usersettings_IPAddress').val(' ');
    }
    if ($('#SmsUsersettings_WebPushDeliveryEnabled').is(':checked')) {
        $('#SmsUsersettings_WebPushDeliveryEnabled').prop('checked', true);
        $("#webPushUrlDiv").show();
    }
    else {
        $("#webPushUrlDiv").hide();
        $('#SmsUsersettings_WebPushUrl').val(' ');
    }
}

//For the save setting tab data
function SaveData() {
    if ($("#Usersettings_IpValidateForLogin").is(":checked")) {
        if ($("#Usersettings_IPAddress").val() == "") {
            alert("Please enter IP address.")
            $("#Usersettings_IPAddress").focus();
            return false;
        }
    }
    if ($('#SmsUsersettings_WebPushDeliveryEnabled').is(':checked')) {
        if ($('#SmsUsersettings_WebPushUrl').val() == "") {
            alert("Please enter web url.")
            $("#SmsUsersettings_WebPushUrl").focus();
            return false;
        }
    }
    // return true;
}

// For the picture upload
document.getElementById('myFile').addEventListener('change', function () {
    var file = this.files[0];
    if (file) {
        var formData = new FormData();
        formData.append('file', file);
        $.ajax({
            type: 'POST',
            //url: '@Url.Action("SaveProfilePic", "MyProfile", new { area = "Client" })',
            url: '/Client/MyProfile/SaveProfilePic',
            data: formData,
            processData: false,
            contentType: false,
            success: function (data) {
                var imagePath = '@Url.Content("~/Image/ProfilePic/")' + data;
                $('#ProfilePic').css('background-image', imagePath);
                //$('#ProfilePic').attr('src', imagePath);
            },
            error: function (xhr, status, error) {
                Swal.fire('Error!', 'There was a problem uploading your profile picture.', 'error');
            },
            complete: function () {
                location.reload(true);
            }
        });
    }
    else {
        alert("Please select file");
    }
});

//For the picture remove
function RemoveProfilePic() {
    Swal.fire({
        title: 'Are you sure you want to delete the proflie picture?',
        text: "You won't be able to revert this!",
        icon: 'warning',
        showCancelButton: true,
        confirmButtonColor: 'var(--ar-primary)',
        cancelButtonColor: 'var(--ar-danger)',
        confirmButtonText: 'Yes, delete it!'
    }).then((result) => {
        if (result.isConfirmed) {
            //var url = '@Url.Action("RemoveProfilePic", "MyProfile", new { area = "Client" })';
            var url = '/Client/MyProfile/RemoveProfilePic';
            var backgroundImage = $('#ProfilePic').css('background-image');
            var imageUrl = backgroundImage.replace(/^url\(["']?/, '').replace(/["']?\)$/, ''); // Extract the URL from the CSS background-image property
            var imageName = imageUrl.substring(imageUrl.lastIndexOf('/') + 1); // Extract the image name
            let formdata = { profilePic: imageName };
            $.post(url, formdata, function (data) {
                $('#ProfilePic').attr('src', '');
            }).fail(function (xhr, status, error) {
                Swal.fire('Error!', 'There was a problem deleting your profile picture.', 'error');
            }).done(function () {
                location.reload(true);
            });
        }
    });
}