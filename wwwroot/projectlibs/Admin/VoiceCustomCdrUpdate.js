$(document).ready(function () {

    const $userName = $('#UserName');
    const $fromDate = $('#FromDate');
    const $toDate = $('#ToDate');
    const $campaignSelect = $('#CampaignName');
    const $showReport = $('#showReport');

    // Get Campaigns
    $('#submitGet').click(function () {
        $showReport.hide();

        const userName = $userName.val();
        const fromDate = $fromDate.val();
        const toDate = $toDate.val();

        if (!userName || !fromDate || !toDate) {
            showNotification('danger', 'Please fill all fields.');
            $showReport.hide();
            $('#divCampaign').hide();
            return;
        }

        $.ajax({
            url: '/Admin/CustomCDRUpdate/GetUserCampaigns',
            type: 'GET',
            data: { userName, fromDate, toDate },
            success: function (data) {
                $campaignSelect.empty().append('<option value="">-- Select --</option>');
                if (data.success === false) {
                    showNotification('danger', data.message);
                    return;
                }
                if (data.length === 0) {
                    showNotification('danger', 'No campaigns found.');
                    return;
                }

                $.each(data, function (_, item) {
                    $campaignSelect.append(`<option value="${item.id}">${item.name}</option>`);
                });

                $('#divCampaign').show();
            },
            error: function () {
                showNotification('danger', 'Error fetching campaign data.');
            }
        });
    });

    // Filter campaign data
    $('#submitFilter').click(FilterData);

    function FilterData() {
        const userName = $userName.val();
        const fromDate = $fromDate.val();
        const toDate = $toDate.val();
        const VoiceCampaignId = $campaignSelect.val();

        if (!userName || !fromDate || !toDate || !VoiceCampaignId) {
            showNotification('danger', 'Please fill all required fields and select a campaign.');
            $showReport.hide();
            return;
        }

        $showReport.show().html(`
                <div class="d-flex justify-content-center align-items-center" style="min-height: 150px;">
                    <div class="spinner-border text-primary" role="status" style="width: 3rem; height: 3rem;">
                        <span class="visually-hidden">Loading...</span>
                    </div>
                </div>
            `);


        $.ajax({
            type: "POST",
            url: '/Admin/CustomCDRUpdate/FilterData',
            data: { userName, fromDate, toDate, VoiceCampaignId },
            success: function (response) {
                $showReport.empty().append(response);
            },
            error: function (xhr) {
                $showReport.empty().append(xhr.responseText || "An error occurred.");
            }
        });
    }

    // Update Custom Voice Call
    window.UpdateCustomVoiceCall = function () {
        const rowToUpdate = $('#RowToUpdate').val();
        const fromStatus = $('#FromStatus').val();
        const toStatus = $('#ToStatus').val();
        const callDuration = $('#CallDuration').val();
        const cost = $('#Cost').val();
        const VoiceCampaignId = $campaignSelect.val();
        const userName = $userName.val();

        const url = '/Admin/CustomCDRUpdate/UpdateCustomVoiceCall'

        if (rowToUpdate > 20000) {
            showNotification('danger', 'Please enter less than 20,000 records to update.');
            return;
        }

        if (VoiceCampaignId <= 0) {
            showNotification('danger', 'Please select a campaign.');
            return;
        }

        if (toStatus === 'ANSWERED' && (callDuration == 0 || cost == 0)) {
            showNotification('danger', 'Please enter Call Duration and Cost for ANSWERED status.');
            return;
        }

        const updateButton = $(this);
        updateButton.prop('disabled', true);
        $showReport.append('<h4>It will take some time to update the record...</h4>');

        $.post(url, { rowToUpdate, fromStatus, toStatus, callDuration, cost, VoiceCampaignId, userName })
            .done(function (response) {
                if (response.success) {
                    FilterData();
                    showNotification('success', `${response.message}`);
                } else {
                    showNotification('danger', response.message);
                }
            })
            .fail(function (xhr) {
                showNotification('danger', 'An error occurred: ' + xhr.statusText);
            });
    };
});