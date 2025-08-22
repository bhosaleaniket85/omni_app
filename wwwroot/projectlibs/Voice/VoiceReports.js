function getRow(tab) {
    return $(`#${tab}-SearchRow`);
}

function resetSearchRow(tab) {
    const row = getRow(tab);
    row.find(".FromDate, .ToDate, .CommonVoiceCampaignId, .Number, .Month, .Year").val("");
    row.find(".is-monthwise").prop('checked', false);
    row.find(".campaign-group").addClass("d-none");
    row.find(".btnSearch").addClass("d-none");
    row.find(".CommonVoiceCampaignId").empty().append('<option value="">All</option>');
    row.find(".date-fields").removeClass("d-none");
    row.find(".monthwise-fields").addClass("d-none");
}

function getSearchData(tab) {
    const row = getRow(tab);
    const data = {
        TabId: tab,
        FromDate: row.find(".FromDate").val(),
        ToDate: row.find(".ToDate").val()
    };

    if (tab === "GUI" || tab === "Search") {
        data.CommonVoiceCampaignId = row.find(".CommonVoiceCampaignId").val();
        data.Number = row.find(".Number").val();
    }

    if (tab === "Summary") {
        data.IsMonthwise = row.find(".is-monthwise").is(":checked");
        data.Month = row.find(".Month").val();
        data.Year = row.find(".Year").val();
    }

    if (tab === "Schedule") {
        data.CommonVoiceCampaignId = row.find(".CommonVoiceCampaignId").val();
    }

    return data;
}

function clearResultContainers() {
    $("#GUIResultsContainer, #SearchResultsContainer, #APIResultsContainer, #SummaryResultsContainer, #ScheduleResultsContainer").html("");
}

function reinitializeGrid(containerSelector) {
    $(`${containerSelector} .mvc-grid`).each(function () {
        new MvcGrid(this);
    });
}

// Load Campaigns
$(document).on("click", ".btnLoadCampaigns", function () {
    const tab = $(this).data("tab");
    const row = getRow(tab);
    const startDate = row.find(".FromDate").val();
    const endDate = row.find(".ToDate").val();
    const campaignGroup = row.find(".campaign-group");
    const campaignDropdown = campaignGroup.find(".CommonVoiceCampaignId");

    if (!startDate || !endDate) {
        showNotification('danger', 'Please select both From Date and To Date.');
        return;
    }

    clearResultContainers();

    $.get("/Voice/VoiceReports/GetUserCampaigns", {
        userName: "",
        fromDate: startDate,
        toDate: endDate,
        isApi: tab === "API",
        isSchedule: tab === "Schedule",
    }).done(function (data) {
        if (data?.length > 0) {
            campaignDropdown.empty().append('<option value="">All</option>');
            $.each(data, function (i, item) {
                campaignDropdown.append(`<option value="${item.id}">${item.name}</option>`);
            });
            campaignGroup.removeClass("d-none");
            row.find(".btnSearch").removeClass("d-none");
        } else {
            campaignGroup.addClass("d-none");
            row.find(".btnSearch").addClass("d-none");
            showNotification('danger', 'No campaigns found');
        }
    }).fail(function () {
        campaignGroup.addClass("d-none");
        row.find(".btnSearch").addClass("d-none");
        showNotification('danger', 'Error loading campaigns');
    });
});

// Search Button Click
$(document).on("click", ".btnSearch", function () {
    const tab = $(this).data("tab");
    const row = getRow(tab);
    const resultContainerId = `#${tab}ResultsContainer`;
    const data = getSearchData(tab);

    // Validate Date
    if (tab !== "Summary" || !data.IsMonthwise) {
        if (!data.FromDate || !data.ToDate) {
            showNotification('danger', 'Please select both From Date and To Date.');
            return;
        }
    }

    // Validate Number
    if (tab === "Search" && !data.Number) {
        showNotification('danger', 'Please enter number.');
        return;
    }

    if (tab === "Summary" && data.IsMonthwise && (!data.Month || !data.Year)) {
        showNotification('danger', 'Please select both Month and Year for monthwise report.');
        return;
    }

    $.get("/Voice/VoiceReports/LoadVoiceReport", data, function (res) {
        $(resultContainerId).html(res);

        let newContainerId = "";
        switch (tab) {
            case "GUI": newContainerId = "campaignGUIGridContainer"; break;
            case "Search": newContainerId = "campaignSearchGridContainer"; break;
            case "API": newContainerId = "campaignAPIGridContainer"; break;
        }
        $("#currentGridContainerId").val(newContainerId);

        reinitializeGrid(resultContainerId);
    });
});

// Tab Switch
$('a[data-bs-toggle="tab"], button[data-bs-toggle="tab"]').on('shown.bs.tab', function (e) {
    const tab = $(e.target).attr('data-bs-target')?.replace('#', '') || $(e.target).attr('href')?.replace('#', '');
    if (!tab) return;

    resetSearchRow(tab);
    clearResultContainers();
    $("#currentGridContainerId").val("");

    $("#FilterNumber, #FilterCallerId, #FilterCallStatus").val("");
    sessionStorage.removeItem('filterNumber');
    sessionStorage.removeItem('filterCallerId');
    sessionStorage.removeItem('filterCallStatus');

    const row = getRow(tab);
    if (tab === "Summary" || tab === "Search") {
        row.find(".btnSearch").removeClass("d-none");
    }

    $('.mvc-grid').each(function () {
        if (this.grid) delete this.grid;
    });
});

// Monthwise Toggle
$(document).on("change", ".is-monthwise", function () {
    const row = $(this).closest(".row");
    const isChecked = $(this).is(":checked");
    row.find(".date-fields").toggleClass("d-none", isChecked);
    row.find(".monthwise-fields").toggleClass("d-none", !isChecked);
});
