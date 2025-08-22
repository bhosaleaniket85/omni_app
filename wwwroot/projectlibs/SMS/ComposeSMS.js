/*//Script For filter grid */
//On close the template modal clear the serached value from serachBox
//var opensenderid = isOpenSenderId;


$('.btn-close').click(function () {
    document.getElementById('GridSearch').value = "";//For template
    document.getElementById('FilterGroupName').value = "";//For group
});
//For template grid filter
const setSenderIdElement = document.getElementById('setSenderId');
const FilterGridSearch = document.getElementById('GridSearch');
document.getElementById("GridSearch").addEventListener("input", function () {
    const grid = new MvcGrid(document.querySelector("#TemplateGrid"));
    const senderIdText = setSenderIdElement.textContent; // Get the text content
    const senderId = senderIdText.split(':')[1].trim(); // Extract the actual SenderId value
    grid.url.searchParams.set("search", FilterGridSearch.value);
    // grid.url.searchParams.set("search", this.value);
    grid.url.searchParams.set("SenderId", senderId);
    grid.reload();
});
//For Group grid filter
const FilterGroupName = document.getElementById('FilterGroupName');
document.getElementById("FilterGroupName").addEventListener("input", function () {
    const grid = new MvcGrid(document.querySelector("#GroupGrid"));
    grid.url.searchParams.set("GroupName", FilterGroupName.value);
    grid.reload();
});

/*//Script for Schedule */
//schedule date time hide show
$(document).ready(function () {
    $('#Schedulefor').change(function () {
        var MobileNumber = $('#Schedulefor').is(':checked') ? 1 : 0;
        $("#ScheduleDiv").toggle();
    });
    DisplayOption();

    $('#TinyUrl').change(function () {
        //    var isTinyUrl = $('#TinyUrl').is(':checked') ? 1 : 0;
        if ($(this).is(':checked')) {
            var textMessage = $('#textInput').val();
            var updatedMessage = SetTinyURL(textMessage);
            $('#textInput').val(updatedMessage); //Update input with the new message
            var formData = {
                isTinyUrl: 1,
                //isTinyUrl: isTinyUrl,
                textMessage: updatedMessage
            };
            //var url = '/Sms/ComposeSMS/TinyUrlConverting';
            //$.post(url, formData, function (response) {
            //});
        }
    });
});

function SetTinyURL(text) {
    var urlRegex = /(https?:\/\/[^\s]+|www\.[^\s]+)/g; //Regex to match URLs
    return text.replace(urlRegex, function (url) {
        var hfTinyUrls = $('#hfTinyUrl');
        var TinyUrl = hfTinyUrls.val().split(',');
        var index = TinyUrl.length + 1; //Calculate next index
        var prefix = GetPrefix(index).trim();
        var tinyLink = `sm01.in/${prefix}XXXXXX`; //tiny link format
        hfTinyUrls.val((i, val) => val + `${tinyLink}|${url.trim()},`);
        return tinyLink;
    });
}
function GetPrefix(i) {
    const prefixes = 'ABCDEFGHIJKLMNOP'; // Up to 16 prefixes
    return prefixes[i - 1] || 'A'; // Defaults to 'A' if i is out of bounds
}

function DisplayOption() {
    if ($('#Schedulefor').is(':checked')) {
        $('#Schedulefor').prop('checked', true);
        $("#ScheduleDiv").show();
    }
    else {
        $("#ScheduleDiv").hide();
    }
}

//text output
function copyText() {
    var inputText = document.getElementById("textInput").value;
    document.getElementById("outputTextArea").value = inputText;

    displayCharCounts(document.getElementById("textInput"));//count template text
}

//count phone numbers
const textNumbers = document.getElementById('textNumbers');
const CountNumbers = document.getElementById('CountNumbers');
textNumbers.addEventListener('input', function () {
    const num = textNumbers.value;
    const numArray = num.trim().split(',');
    const numLength = numArray.length;
    CountNumbers.textContent = numLength;
});

//validate numbers and set into textbox from group
// function ValidateAndManageNumber(elem) {
//     var totalContacts = 0;;// eval(GetElement('CountNumbers').innerHTML);
//     var str = elem.value;
//     str = str.replace(/\n/g, ",")
//     txtTo.value = str;
//     var TotalLength = str.toString().length;
//     var the_char_Start = str.charAt(0);
//     if (the_char_Start == ",") {
//         var x = str.toString().substring(1, TotalLength);
//         txtTo.value = x;
//     }
//     var the_char_End = str.charAt(TotalLength - 1);
//     if (the_char_End == ",") {
//         str = txtTo.value;
//         TotalLength = str.toString().length;
//         var x = str.toString().substring(TotalLength - 1, 0);
//         txtTo.value = x;
//     }
//     var strArray = txtTo.value.split(",");
//     for (var i = 0; i < strArray.length; i++) {
//         var x = strArray[i];
//         if (isNaN(strArray[i]) || strArray[i].indexOf(" ") != -1) {
//             strArray.splice(i, 1);
//         }
//     }
//     var numberCount = eval(txtTo.value == "" ? "0" : strArray.length);
//     GetElement('CountNumbers').innerHTML = numberCount + totalContacts;
//     txtTo.value = strArray.join(",");
// }

//for send now button
function changeText() {
    document.querySelector('.sendnowbtn .text').innerHTML = `Send Now ..<i class="fa fa-truck"></i> `;
    document.querySelector('.sendnowbtn .text-wrapper').classList.add('animated');
}

function resetText() {
    document.querySelector('.sendnowbtn .text').innerHTML = '<i class="fa fa-paper-plane"></i> Send Now';
    document.querySelector('.sendnowbtn .text-wrapper').classList.add('animated');
}
//For senderId input text validation
function onlyAlphabets(e, t) {
    try {
        if (window.event) {
            var charCode = window.event.keyCode;
        }
        else if (e) {
            var charCode = e.which;
        }
        else { return true; }
        if ((charCode > 64 && charCode < 91) || (charCode > 96 && charCode < 123)) {
            updateSenderId();
            return true;
        }
        else
            return false;
    }
    catch (err) {
        alert(err.Description);
    }
}

//senderId show in mobile
function updateSelectedOption() {
    var selectElement = document.getElementById("selectSenderId");
    var selectedOption = selectElement.options[selectElement.selectedIndex].text;
    document.getElementById("selectedOption").innerText = selectedOption;
}
function updateSenderId() {
    document.getElementById("selectedOption").innerText = $('#txtSenderId').val();
}

function updateTime() {
    var now = new Date();
    var hours = now.getHours();
    var minutes = now.getMinutes();
    // Add leading zero if minutes is less than 10
    minutes = minutes < 10 ? '0' + minutes : minutes;
    var timeString = hours + ' : ' + minutes;
    document.getElementById('current-time').textContent = timeString;
}

// Update time every second
setInterval(updateTime, 1000);
// Initial call to display time immediately
updateTime();

////Script for Template or group selection
////   OR
////shown file name or count the total numbers from file 
//On channel change bind sederId or route list
function renderDataOnSelectChange(selectElement) {
    var selectedValue = selectElement.value;
    var url = '/SMS/ComposeSMS/BindData';
    var smsType;
    if (selectedValue) {
        var formData = {
            smsType: selectedValue
        };
        //var isOpenSenderId = Html.Raw(isOpenSenderId.ToString().ToLower());
        $.post(url, formData, function (response) {
            //          var option;
            //         var senderIdSelect = document.getElementById("selectSenderId");
            //         var routeSelect = document.getElementById("selectRoute");
            //         senderIdSelect.innerHTML = '<option>Select SenderId</option>';
            // senderIdSelect.remove(option); // Clear existing options
            // response.forEach(function(sender) {
            //     var option = document.createElement("option");
            //     option.value = sender.value;
            //     option.text = sender.text;
            //     senderIdSelect.add(option);
            // });
            // Response is in partial view HTML
            var container = document.createElement('div');
            container.innerHTML = response;
            //var isOpenSenderId = @Html.Raw(isOpenSenderId.ToString().ToLower());
            console.log("isOpenSenderId value:", isOpenSenderId);

            //// Update SenderId dropdown
            if (!isOpenSenderId) {
                var senderSelect = document.getElementById("selectSenderId");
                var newSenderSelect = container.querySelector('#selectSenderId');
                senderSelect.innerHTML = newSenderSelect.innerHTML;
                //DLTTemplateIdInput not editable
                $('#DLTTemplateIdInput').prop('disabled', true);
            }

            // Update Route dropdown
            var routeSelect = document.getElementById("selectRoute");
            var newRouteSelect = container.querySelector('#selectRoute');
            routeSelect.innerHTML = newRouteSelect.innerHTML;
        });
    }
}

//set Templates according to senderId
$(document).ready(function () {
    $('#selecttemplate').on('show.bs.modal', function () {
        if (isOpenSenderId) {
            if ($('#txtSenderId').val() == null || $('#txtSenderId').val() == "") {
                $('#selecttemplate').modal('hide');
                Swal.fire({
                    title: 'Please enter SenderId and then after you choose the templates.',
                    icon: 'warning',
                    confirmButtonColor: 'var(--ar-primary)',
                    confirmButtonText: 'Ok'
                });
                return false;
            }
            else {
                loadTemplates();
            }
        }
        else {
            var selectElement = document.getElementById("selectSenderId");
            enteredSenderId = selectElement.options[selectElement.selectedIndex].text;
            if (enteredSenderId == "") {
                $('#selecttemplate').modal('hide');
                Swal.fire({
                    title: 'Please enter SenderId and then after you choose the templates.',
                    icon: 'warning',
                    confirmButtonColor: 'var(--ar-primary)',
                    confirmButtonText: 'Ok'
                });
                return false;
            }
            else {
                loadTemplates();
            }
        }
    });
    function loadTemplates(page = 1) {
        //var isOpenSenderId = (typeof isOpenSenderId !== "undefined") ? JSON.parse(isOpenSenderId) : false;
        //var isOpenSenderId = Html.Raw(isOpenSenderId.ToString().ToLower());
        var enteredSenderId;
        if (isOpenSenderId) {
            enteredSenderId = $('#txtSenderId').val(); // fetch from text input
        } else {
            var selectElement = document.getElementById("selectSenderId");
            enteredSenderId = selectElement.options[selectElement.selectedIndex].text; // fetch from dropdown
        }
        var url = '/SMS/ComposeSMS/TemplateList';
        $.get(url, { SenderId: enteredSenderId, page: page }, function (data) {
            $('#divTemplate').html(data);
            $('#setSenderId').text('Selected SenderId : ' + enteredSenderId); // Update text content
            attachPagerEvents(loadTemplates);
        });
    }
});
//set selected templates DLTTemplateId
function onSelectTemplate(checkbox, DLTTemplateId, TemplateType, TemplateText) {
    const isChecked = checkbox.checked;
    const userTemplateId = checkbox.id;
    if (TemplateType == 1) { //1 Normal
        $('#divMessageText').val('en').prop('disabled', true); // Set to 'en' and make read-only
    }
    else if (TemplateType == 2) {//2 Unicode
        $('#divMessageText').prop('disabled', false); // Make selectable
    }
    if (isChecked) {
        $('#selecttemplate').modal('hide');
    }
    $('#DLTTemplateIdInput').val(DLTTemplateId);
    $('#textInput').val(TemplateText);//set template text in message area
    copyText();
    //$('#outputTextArea').val(TemplateText);//set template text in mobile message area
    //$('#selecttemplate').modal('hide'); // Close the modal after selecting template
    // const GridSearch = document.getElementById('GridSearch');// clear the searched content
    // const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    // GridSearch.value = "";
    // grid.url.searchParams.set("GridSearch", GridSearch.value);
    // grid.reload();
}

//set groups according to logedin user
$(document).ready(function () {
    $('#selectgroup').on('show.bs.modal', function () {
        loadGroups();
    });
    function loadGroups() {
        const groupName = document.getElementById('FilterGroupName').value;
        const url = '/SMS/ComposeSMS/GroupList';
        $.get(url, { GroupName: groupName }, function (data) {
            $('#divGroup').html(data);
            attachPagerEvents(loadGroups);
        });
    }
});

function sanitizeFileName(fileName) {
    return fileName.replace(/[^a-zA-Z0-9]/g, "_");
}
//for upload file
let totalSelectedContacts = 0;
//function displayFileName() {
//    var fileInput = document.getElementById('hidefile');
//    var fileNameContainer = document.getElementById('fileName');
//    var countNumbersContainer = document.getElementById('CountNumbers');

//    if (fileInput.files.length > 0) {
//        var fullFileName = fileInput.files[0].name;
//        // var firstChars = fullFileName.substring(0, 4);
//        // var lastChars = fullFileName.substring(fullFileName.length - 5);
//        // var displayFileName = firstChars + lastChars;
//        var start = fullFileName.slice(0, 8);
//        var end = fullFileName.slice(-10);
//        var truncatedFileName = start + '...' + end;
//        //fileNameContainer.textContent = truncatedFileName;

//        var sanitizedFileName = sanitizeFileName(truncatedFileName);

//        // Read file content and count total numbers
//        var file = fileInput.files[0];
//        var reader = new FileReader();
//        reader.onload = function (e) {
//            var fileContent = e.target.result;
//            var rows = fileContent.split(/\r?\n/); // Split content by new lines
//            var numbers = rows.slice(1).filter(Boolean); // Remove the header and any empty lines
//            var totalNumbers = numbers.length;
//            // Store the numbers in a variable
//            var numbersArray = numbers.map(Number);

//            if (Array.isArray(numbersArray) && numbersArray.length > 0 && numbersArray.every(num => !isNaN(num))) {
//                totalSelectedContacts += totalNumbers;
//                countNumbersContainer.textContent = totalSelectedContacts;
//                $('#fileList').append(`<li id="file-${sanitizedFileName}"><span class="pull-left">${truncatedFileName} ( ${totalNumbers} ) </span>
//                                                      <a class="pull-left no-padding remove-group me-2" title="Remove" onclick="removeGroupOrFile('${sanitizedFileName}',null, ${totalNumbers})"><i class="fa fa-trash-alt"></i> </a>
//                                                      </li>`);
//            }
//            else {
//                alert("No number found.");
//            }
//        };
//        reader.readAsText(file);
//    } else {
//        fileNameContainer.textContent = '';
//    }
//}

//For get checked groups total contacts
let selectedGroupIds = [];
let selectedGroupNames = [];
let selectedTotalContacts = [];
function onSelectGroupCheckbox(checkbox, totalContacts) {
    const isChecked = checkbox.checked;
    const groupId = checkbox.id;
    const groupName = $(checkbox).closest('tr').find('td:nth-child(2)').text(); // Assuming group name is in the second column
    totalContacts = parseInt(totalContacts);
    //console.log(`Checkbox with ID ${groupId} and Total Contacts ${totalContacts} is now ${isChecked ? 'checked' : 'unchecked'}`);
    if (isChecked) {
        if (!selectedGroupIds.includes(groupId)) {
            totalSelectedContacts += totalContacts;
            selectedGroupIds.push(groupId);
            selectedGroupNames.push(groupName);
            selectedTotalContacts.push(totalContacts);
        }
        $('#selectgroup').modal('hide');
    } else {
        const index = selectedGroupIds.indexOf(groupId);
        if (index > -1) {
            totalSelectedContacts -= totalContacts;
            selectedGroupIds.splice(index, 1);
            selectedGroupNames.splice(index, 1);
            selectedTotalContacts.splice(index, 1);
        }
    }
    // Update the total numbers in count field
    $('#CountNumbers').text(totalSelectedContacts);
    // Update the list
    $('#groupList').empty();
    for (let i = 0; i < selectedGroupIds.length; i++) {
        $('#groupList').append(`<li id="group-${selectedGroupIds[i]}">
                                                                        <span class="pull-left"> ${selectedGroupNames[i]} ( ${selectedTotalContacts[i]} ) </span>
                                                                        <a class="pull-left no-padding remove-group me-2" title="Remove" onclick="removeGroupOrFile(null,'${selectedGroupIds[i]}', ${selectedTotalContacts[i]})"><i class="fa fa-trash-alt"></i> </a>
                                                                        </li>`);
    }
}

//On click remove selected groups
function removeGroupOrFile(fileName, groupId, totalContacts) {
    Swal.fire({
        title: 'Are you sure, You want to remove this group?',
        text: "You won't be able to revert this!",
        icon: 'warning',
        showCancelButton: true,
        confirmButtonColor: 'var(--ar-primary)',
        cancelButtonColor: 'var(--ar-danger)',
        confirmButtonText: 'Yes, delete it!'
    }).then((result) => {
        if (result.isConfirmed) {
            totalSelectedContacts -= totalContacts;
            const index = selectedGroupIds.indexOf(groupId);
            if (index > -1) {
                selectedGroupIds.splice(index, 1);
                selectedGroupNames.splice(index, 1);
                selectedTotalContacts.splice(index, 1);
            }
            // Remove the specific list item
            $(`#group-${groupId}`).remove();
            $(`#file-${fileName}`).remove();

            $('#CountNumbers').text(totalSelectedContacts);
        }
    });
}

// General pagination function
function attachPagerEvents(loadFunction) {
    $('.mvc-grid-pager button').off('click').on('click', function () {
        var page = $(this).data('page');
        if (page) {
            loadFunction(page);
        }
    });
    $('.mvc-grid-pager-rows').off('change').on('change', function () {
        loadFunction();
    });
}

function GetExtendedChar(str) {
    var gsm = "^{}\[~]|€\"";
    var extendedChar = 0;
    for (var i = 0; i < str.length; i++) {
        var letter = str[i];
        var letterInAlfabet = gsm.indexOf(letter) !== -1;
        if (letterInAlfabet) {
            extendedChar = extendedChar + 1;
        }
        try {
            //var newLines = str.match(/(\r\n|\n|\r)/g);
            //var addition = 0;
            //if (newLines != null) {
            //    addition = newLines.length;
            //}
            //extendedChar = extendedChar + addition;
        } catch (e) { }

    }
    return extendedChar;
}
//Count the character
function displayCharCounts(element) {
    var e = document.getElementById("divMessageText");
    var language = e.options[e.selectedIndex].text;
    var maxlength = element.getAttribute('maxlength');
    if (language != 'ENGLISH') {
        maxlength = 737;
    }
    var enforceLength = false;
    if (element.getAttribute('lengthcut') != null && element.getAttribute('lengthcut').toLowerCase() == 'true') {
        enforceLength = true;
    }
    //Replace \r\n with \n then replace \n with \r\n
    //Can't replace \n with \r\n directly because \r\n will be come \r\r\n

    //We do this because different browsers and servers handle new lines differently.
    //Internet Explorer and Opera say a new line is \r\n
    //Firefox and Safari say a new line is just a \n
    //ASP.NET seems to convert any plain \n characters to \r\n, which leads to counting issues
    var value = element.value.replace(/\u000d\u000a/g, '\u000a').replace(/\u000a/g, '\u000d\u000a');
    var currentLength = value.length;
    var remaining = 0;
    var total = parseInt(currentLength);
    var totaluni = (total);
    var extendedChar = GetExtendedChar(element.value);
    currentLength = currentLength + extendedChar;
    remaining = maxlength - currentLength;
    var lblCounterInfo = document.getElementById('lblCounterInfo');
    lblCounterInfo.innerHTML = currentLength + ' Characters Used';

    if (remaining >= 0) {
        lblCounterInfo.style.color = 'green';
        //lblCounterInfo.innerHTML += '&nbsp;&nbsp; Character(s) Left : ' + remaining;
    }
    else {
        if (enforceLength == true) {
            value = value.substring(0, maxlength);
            element.value = value;
            element.setSelectionRange(maxlength, maxlength);
            //lblCounterInfo.style.color = 'green';
            //lblCounterInfo.innerHTML = '0 characters remaining';
        }
        else {
            //Non-negative
            remaining = Math.abs(remaining);
            lblCounterInfo.style.color = 'red';
            lblCounterInfo.innerHTML = 'Over by ' + remaining + ' character';
            if (remaining != 1)
                lblCounterInfo.innerHTML += 's';
            lblCounterInfo.innerHTML += '!';
        }
    }
    var messageCount = 1;
    //Count the message
    var x = 1;
    if (language == 'ENGLISH') {
        if (total > 160) {
            total = total - 153;
            x = x + (total / 153);
            x = Math.floor(x);
            if ((total % 153) != 0) {
                x++;
                messageCount = x;
            }
        }
        messageCount = x;
    }
    else {
        var y = 1;
        if (totaluni > 70) {
            totaluni = totaluni - 67;
            y = y + (totaluni / 67);
            y = Math.floor(y);
            if ((totaluni % 67) != 0) {
                y++;
                messageCount = y;
            }
        }
        messageCount = y;
    }
    lblCounterInfo.innerHTML += " Count " + messageCount;
}
//Validate all the inputs
//function ValidateControlsBeforSend() {
//    debugger;
//    var txtSenderId = $('#txtSenderId').val();
//    var ddlSenderId = $('#selectSenderId');
//    //var selectedSenderId = ddlSenderId.innerHTML;
//    if (ddlSenderId == "" && ddlSenderId == null || txtSenderId == "") {
//        alert("Please select a SenderId!");
//        $('#txtSenderId').focus();
//        return false;
//    }
//    var ddlUserRouting = $('#selectRoute').val();
//    var selctedRouting = ddlUserRouting.options[ddlUserRouting.selectedIndex].value;
//    if (selctedRouting <= 0) {
//        alert("Please select a Route!");
//        ddlUserRouting.focus();
//        return false;
//    }
//    var txtCampaignName = $('#txtCampaignName').val();
//    if (txtCampaignName == "") {
//        alert("Please enter Campaign Name!");
//        $('#txtCampaignName').focus();
//        return false;
//    }
//    var textInput = $('#textInput').val();
//    if (textInput == "") {
//        alert("Please enter Message!");
//        $('#textInput').focus();
//        return false;
//    }

//    var url = '/SMS/ComposeSMS/SendMessage';
//    let formData = {
//    };
//    $.post(Url, null, function (data) {

//    });
//    return true;
//}
/*//Script for message text language change on change language */
var textInput = document.getElementById('textInput');
var langControl;
google.load("elements", "1", { packages: "transliteration" });
google.setOnLoadCallback(loadTranslit('en'));
function loadTranslit(lang) {
    if (!$("#transliterationcss").length) {
        $("head").append("<link id='transliterationcss'>");
        css = $("head").children(":last");
        css.attr({
            rel: "stylesheet",
            type: "text/css",
            href: "~/gtrans/transliteration.css"
        });
    }
    $.getScript('/gtrans/transliteration.js').done(function (script, textStatus) {
        var options = {
            sourceLanguage: 'en',
            destinationLanguage: ['hi', 'bn', 'gu', 'kn', 'ml', 'mr', 'ne', 'or', 'pa', 'sa', 'si', 'ta', 'te', 'ur'],
            shortcutKey: 'ctrl+g',
            transliterationEnabled: true
        };
        // Create an instance on TransliterationControl with the required options.
        langControl = new google.elements.transliteration.TransliterationControl(options);
        // Enable transliteration in the editable DIV with id
        langControl.makeTransliteratable([textInput]);
        if (langControl.isTransliterationEnabled()) {
            langControl.disableTransliteration();
        }
        try {
            var e = jQuery.Event("keydown");
            e.which = 71; // # Some key code value
            e.ctrlKey = true;
            control.trigger(e);
        } catch (e) {
        }
    })
}

function ReLoadLangControl(langdd) {
    var lang = langdd.value;
    $.ajaxSetup({
        cache: true
    });
    if (!langControl) {
        console.error('LangControl is not initialized yet');
        return;
    }
    if (lang == 'en') {
        if (langControl.isTransliterationEnabled()) {
            langControl.disableTransliteration();
        }
    }
    else {
        if (!langControl.isTransliterationEnabled()) {
            langControl.enableTransliteration();
        }
        langControl.setLanguagePair(google.elements.transliteration.LanguageCode.ENGLISH, lang);
    }
}