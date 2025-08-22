    btnFilter.addEventListener('click', e => {
        debugger;
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    grid.url.searchParams.set("CampaignName", FilterCampaignName.value);
    grid.url.searchParams.set("ChannelNumber", FilterChannelNumber.value);
    grid.reload();
    })
    //filter button
    //clear button
    btnClear.addEventListener('click', e => {
        const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    FilterCampaignName.value = "";
    FilterChannelNumber.value = "";
    grid.url.searchParams.set("CampaignName", FilterCampaignName.value);
    grid.url.searchParams.set("ChannelNumber", FilterChannelNumber.value);
    grid.reload();
    });
    //clear button

    function OnChangeStatus(campaignId, Status) {
        Swal.fire({
            title: 'Are you sure?',
            text: "Want to change the status!",
            icon: 'warning',
            showCancelButton: true,
            confirmButtonColor: 'var(--ar-primary)',
            cancelButtonColor: 'var(--ar-danger)',
            confirmButtonText: 'Confirm'
        }).then((result) => {
            if (result.isConfirmed) {
                ChangeStatus(campaignId, Status);
            }
        });
    }
    function ChangeStatus(campaignId, Status) {
        debugger;
        var url = '/IVR/CampaignInfo/ChangeStatus';

    let formData = {
        campaignId: campaignId,
    statusToUpdate: Status
        };

        $.post(url, formData, function (data, status) {
            showNotification('success', data.message);
        const grid = new MvcGrid(document.querySelector(".mvc-grid"));
        grid.reload
        });
    return false;
    }


    // function redirectToUserManagement(userId) {
    //     var url = '/admin/UserManagement/Index' ;
    //     window.location.href = url;
    // }
