function saveAPIKey() {
    var apiKey = document.getElementById("txtAPIKey").value;

    $.ajax({
        url: 'Client/ManageAPI/SaveMyAPIKey',
        type: 'POST',
        data: { apiKey: apiKey }
    });
}