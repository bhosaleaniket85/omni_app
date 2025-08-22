function OnMakeItDefaultClicked(RouteId) {
    var url = '/SMS/MyRoute/MakeItDefault';

    let formData = {
        RouteId: RouteId,
    };

    $.post(url, formData, function (data, status) {
        Swal.fire({
            icon: 'success',
            title: 'Make Default',
            text: 'Make Default successfully.'
        }).then(() => {
            location.reload();
        });
    }).fail(function (error) {
        Swal.fire({
            icon: 'error',
            title: 'Error',
            text: 'Error: ' + error.responseText
        });
    });

    return false;
}
