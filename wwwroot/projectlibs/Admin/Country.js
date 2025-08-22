//Filter Data
const Country = document.getElementById('Country');
const CountryCode = document.getElementById('CountryCode');
const btnFilter = document.getElementById('btnFilter');
const btnClear = document.getElementById('btnClear');
const FilterCountry = document.getElementById('FilterCountry');
const FilterCountryCode = document.getElementById('FilterCountryCode');
btnFilter.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    grid.url.searchParams.set("CountryName", FilterCountry.value);
    grid.url.searchParams.set("CountryCode", FilterCountryCode.value);
    grid.reload();
})
btnClear.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    FilterCountry.value = "";
    FilterCountryCode.value = "";
    grid.url.searchParams.set("CountryName", FilterCountry.value);
    grid.url.searchParams.set("CountryCode", FilterCountryCode.value);
    grid.reload();
});

//Add new country //Modal open
$('#addCountry').click(function () {
    $('#mdlAddOrEditCountry').modal('show');
    $('#modal-title').text('Create Country');
    ClearData($("#AddOrEditForm"));
});

//Clear the input data
function ClearData($form) {
    $form.find(':input:not(:submit)').val('');
    $form.find(':checkbox, :radio').prop('checked', false);
}

//check country name is already exist
$('#CountryName').on('input', function () {
    var countryName = document.getElementById("CountryName").value;
    $.ajax({
        url: '/Admin/Country/CheckCountryAvailability',
        method: 'get',
        data: { countryName: countryName },
        success: function (data) {
            if (data == true && countryName != null) {
                document.getElementById("CountryName-error").innerText = "'" + countryName + "' is already enterd. Choose another.";
                $("#saveBtn").prop('disabled', true);
            }
            else if (data == false && countryName == null) {
                document.getElementById("CountryName-error").innerText = "country name must required.";
                $("#saveBtn").prop('disabled', true);
            }
            else {
                document.getElementById("CountryName-error").innerText = " ";
                $("#saveBtn").prop('disabled', false);
            }
        },
        error: function (error) {
            console.error('Error checking country name:', error);
        }
    });
});

//Edit country data
function EditData(CountryId) {
    $('#mdlAddOrEditCountry').modal('show');
    $('#modal-title').text('Edit Country');
    var PlaceHolderElement = $('#dvAddEditCountry');
    let formData = {
        countryId: CountryId
    };
    var url = '/Admin/Country/GetCountry';
    $.get(url, formData, function (data) {
        PlaceHolderElement.html(data);
        $('#mdlAddOrEditCountry').modal('show');
    });
}

//Delete country data
function DeleteData(CountryId) {
    Swal.fire({
        title: 'Are you sure?',
        text: "You won't be able to revert this!",
        icon: 'warning',
        showCancelButton: true,
        confirmButtonColor: 'var(--ar-primary)',
        cancelButtonColor: 'var(--ar-danger)',
        confirmButtonText: 'Yes, delete it!'
    }).then((result) => {
        if (result.isConfirmed) {
            var Url = '/Admin/Country/DeleteCountry';
            $.post(Url, { CountryId: CountryId }, function (data) {
                const grid = new MvcGrid(document.querySelector(".mvc-grid"));
                //  grid.reload();
                location.reload(true);
            });
        }
    });
}