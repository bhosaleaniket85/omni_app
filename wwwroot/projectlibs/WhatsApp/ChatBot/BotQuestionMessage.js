
    var _nodeId = $('#NodeId').val();
    var askQuestionModel = function (r) {
          var self = this;
    self.Id = ko.observable(r.Id);
    self.Option = ko.observable(r.Option);
      };
    // Helper function to get URL parameters
    function getUrlParameter(name) {
        name = name.replace(/[\[\]]/g, '\\$&');
    var regex = new RegExp('[?&]' + name + '(=([^&#]*)|&|#|$)');
    var results = regex.exec(window.location.href);
    if (!results) return null;
    if (!results[2]) return '';
    return decodeURIComponent(results[2].replace(/\+/g, ' '));
        }
    $(document).ready(function () {

        LoadVariables();
    LoadData();
        });
    var ddlVeriables = $("#ddlVeriables");
    function LoadVariables() {
            debugger;
    var url = "/WAMessage/WAChatBotFlowBuilder/GetVariableList";
    var botId = getUrlVars()["id"]?.replace('#', '').trim();

    // 1. Try multiple sources for botId
    var botId = $('#FlowChatBotId').val() || // First check hidden field
    getUrlParameter('id') || // Then check URL
    (typeof Model !== 'undefined' && Model.WAFlowChatBotId ? Model.WAFlowChatBotId.toString() : null); // Then check Model

    console.log("Attempting to load variables with botId:", botId);

    if (!botId || isNaN(botId)) {
        console.log("Bot ID not available - this might be a new creation");
    $("#ddlVeriables").html('<option value="0" selected>Variables will load after saving</option>');
    return;
            }

    // Show loading state
    $("#ddlVeriables").html('<option value="0" disabled selected>Loading variables...</option>');

    $.ajax({
        type: "POST",
    url: url,
    data: JSON.stringify({flowChatBotId: parseInt(botId) }),
    contentType: "application/json",
    dataType: "json",
    success: function(response) {
        console.group("Variable List Response");

    // 1. Verify response matches backend structure
    if (!response || !response.success || !response.data) {
        console.error("Invalid response format", response);
    $("#ddlVeriables").html('<option value="0">Error loading variables</option>');
    console.groupEnd();
    return;
                    }

    // 2. Log received data
    console.log("Received variables:", response.data);

    // 3. Populate dropdown
    var $dropdown = $("#ddlVeriables");
    $dropdown.empty().append('<option value="0">Select Variable</option>');

    if (Array.isArray(response.data)) {
        response.data.forEach(function (item) {
            // Match backend SelectListItem structure
            var value = item.value || item.Value;
            var text = item.text || item.Text;

            if (value !== undefined && text !== undefined) {
                $dropdown.append(
                    $('<option>').val(value).text(text)
                );
            }
        });
    console.log("Successfully populated dropdown");
                    } else {
        console.error("Response data is not an array");
    $dropdown.append('<option value="0">Invalid data format</option>');
                    }

    console.groupEnd();
                },
    error: function(xhr, status, error) {
        console.error("AJAX Error:", {
            Status: status,
            Error: error,
            Response: xhr.responseText,
            StatusCode: xhr.status
        });
    $("#ddlVeriables").html('<option value="0">Error loading variables</option>');
                }
            });
        }


    function SetVariableToControl(variable) {
          if (variable != "Variable") {
              var curPos = document.getElementById("QuestionText").selectionStart;
    var text_to_insert = ("{{ " + variable + "}}");
    // setting the updated value in the text area
    var txtTextMessage = $("#QuestionText");
    // will get the value of the text area
    let x = txtTextMessage.val();
    txtTextMessage.val(x.slice(0, curPos) + text_to_insert + x.slice(curPos));
          }
    $("#ddlVeriables").prop("selectedIndex", 0);
      }
    function AppViewModel() {
         var self = this;
    self.QueOptionList = ko.observableArray(); // Put one line in by default
    debugger;
    // Subscribe to changes and trigger ShowHideMedia()



    self.getUniqueIdForSendSms = function () {
             return '_' + Math.random().toString(36).substr(2, 15);
         };
    self.saveQuetionOption = function () {
             debugger;
    debugger;
    var flowChatBotId = getUrlVars()["id"].replace('#', '');
    var NodeId = $('#NodeId').val();
    var FlowType = $('#FlowType').val();

    var QuestionText = $('#QuestionText').val();
    var VariableName = $('#VariableName').val();
    var ddlVariableValidationType = $('#ddlVariableValidationType').val();
    var VariableErrorMessage = $('#VariableErrorMessage').val();

    var FromNodeId = $('#FromNodeId').val();
    var ToNodeId = $('#ToNodeId').val();
    var FromOptionId = $('#FromOptionId').val();
    var ToOptionId = $('#ToOptionId').val();
    var parentid = $('#ParentNodeId').val();

    // Create plain object instead of FormData
    var formData = {
        WAFlowChatBotId: parseInt(flowChatBotId),
    NodeId: NodeId,
    ParentNodeId: parentid,
    FlowType: FlowType,
    QuestionText: QuestionText,
    VariableName: VariableName,
    VariableValidationType: ddlVariableValidationType,
    VariableErrorMessage: VariableErrorMessage,
    FromNodeId: FromNodeId,
    ToNodeId: ToNodeId,
    FromOptionId: FromOptionId,
    ToOptionId: ToOptionId
    };

    $.ajax({
        url: '/WAMessage/WAChatBotFlowBuilder/SaveQuestionMessageData',
    type: "POST",
    contentType: "application/json; charset=utf-8",
    data: JSON.stringify(formData),
    success: function (result) {
        debugger;
    console.log(result);              // pura object dekhne ke liye
    console.log(result.data);         // sirf data part
    console.log(result.data.questionText); // check karo value aa rahi hai ya nahi


    var _askQuestionOptionData = result.data; // already object

    if (_askQuestionOptionData) {
                var questionText = _askQuestionOptionData.questionText;  // direct access

    var _dvBoxItems = document.getElementById('dvBoxItems_' + _nodeId);
    _dvBoxItems.innerHTML = "";

    const content = document.createElement('div');
    content.classList.add('boxContent');

    content.innerHTML = '<span>' + questionText + '</span>';

    _dvBoxItems.appendChild(content);

    mr.updateConnectionNodeLine();

    editor.drawflow.drawflow.Home.data[_nodeId].html =
    '<div id="askQuestionMessage_' + _nodeId + '">' +
        document.getElementById('askQuestionMessage_' + _nodeId).innerHTML +
        '</div>';

    flowChat.UpdateFlowData();
    Swal.fire({title: 'Ask A Question', html: "Question details updated..." });
        }
    },

    error: function (xhr, status, error) {
        console.error("Error occurred:", status, error);
    return false;
                    }
             });
         };
         //ko.bindingHandlers.fileSrc = {
        //    init: function (element, valueAccessor) {
        //        ko.utils.registerEventHandler(element, "change", function () {
        //            var reader = new FileReader();
        //            reader.onload = function (e) {
        //
        //                var value = valueAccessor();
        //                value(e.target.result);
        //            }
        //            reader.readAsDataURL(element.files[0]);
        //        });
        //    }
        //};
        self.updateConnectionNodeLine = function () {
            try {
                editor.updateConnectionNodes('node-' + _nodeId);
            } catch (e) {

            }
        };
     }
    var mr = new AppViewModel();
    debugger;
    var initialMediaType = $('#ddlMediaType').val();
    // mr.mediaType(initialMediaType); // This should trigger the subscription
    // ShowHideMedia(initialMediaType);
    var _askQuestionOptionData = $('#QuestionMessageData').val();
    if (_askQuestionOptionData != null && _askQuestionOptionData != "" && _askQuestionOptionData != undefined) {
         var askQuestionData = JSON.parse(_askQuestionOptionData);
    // ShowHideMedia(askQuestionData.MediaType);
    // var dataList = JSON.parse(askQuestionData.AskQuestionOptionData);

    /* $('#ddlMediaType option[value="' + askQuestionData.MediaType + '"]').attr("selected", "selected");*/
    if (askQuestionData.VariableValidationType != null && askQuestionData.VariableValidationType != '')
    $('#ddlVariableValidationType option[value="' + askQuestionData.VariableValidationType + '"]').attr("selected", "selected");

         //if (askQuestionData.MediaType == 1) {
        //    $("#HeaderText").val(askQuestionData.Link);
        //}
        //else if (askQuestionData.MediaType == 2) {
        //    //content.innerHTML += "<img style='height: 100px; ' src='" + _data.Link + "' /><br>";
        //    $("#imgSourceFile").attr("src", askQuestionData.Link);
        //}
        //else if (askQuestionData.MediaType == 3) {
        //    //  content.innerHTML += `<iframe width='100%' height='100%' src='` + _data.Link + `'></iframe>`;
        //    $('#lblPdfFileName').val(askQuestionData.Link);
        //}
        //$('#FooterText').val(askQuestionData.FooterText);

        //var _optionIds = "";
        //dataList.forEach((item) => {
        //    _optionIds += item.OptionId + ",";
        //    var model = new askQuestionModel({ Id: item.OptionId, Option: item.Option });
        //    mr.QueOptionList.push(model);
        //    mr.updateConnectionNodeLine();
        //});
        //$('#hfOptionIds').val(_optionIds);
    }

    var domElement = document.getElementById('frmAskAQuestion');
    ko.cleanNode(domElement);
    ko.applyBindings(mr, domElement);
    var dvBoxItemsElement = document.getElementById('dvBoxQuetionOptions_' + _nodeId);
    if (dvBoxItemsElement != null) {
        // ko.cleanNode(dvBoxItemsElement);
        ko.applyBindings(mr, dvBoxItemsElement);
     }
    mr.updateConnectionNodeLine();

    function ShowHideMedia(mediaValue) {

         debugger;
    if (mediaValue == 1) {
        document.getElementById('dvHeaderText').style.display = 'block';
    document.getElementById('dvMediaImage').style.display = 'none';
    document.getElementById('dvMediaPDF').style.display = 'none';
         }
    else if (mediaValue == 2) {
        document.getElementById('dvMediaImage').style.display = 'block';
    document.getElementById('dvMediaPDF').style.display = 'none';
    document.getElementById('dvHeaderText').style.display = 'none';
         }
    else if (mediaValue == 3) {
        document.getElementById('dvMediaImage').style.display = 'none';
    document.getElementById('dvMediaPDF').style.display = 'block';
    document.getElementById('dvHeaderText').style.display = 'none';
         }
     }

    function ValidateFile(value) {

         var file = getNameFromPath($(value).val());
    if (file != null) {
             var extension = file.substr((file.lastIndexOf('.') + 1));
    switch (extension) {
                 case 'jpg':
    case 'jpeg':
    case 'png':
    case 'pdf':
    flag = true;
    break;
    default:
    flag = false;
             }
         }

    if (flag == false) {
             var str = value.name;
    var res = str.split("_");
    var data = "_val" + res[1];
    Swal.fire("Error", 'You can upload only jpg, jpeg, png, pdf extension file Only');
    $("#" + value.name).val('');
    return false;
         }
    else {
             var size = ValidateFileSize(value);
    var str = value.name;
    var res = str.split("_");
    var data = "_val" + res[1];
             if (size > 2) {
        Swal.fire("Error", 'You Can Upload file Size Up to 2 MB.');
    $("#" + value.name).val('');
             }
    else {
        $("#" + data).text("");
             }
         }
     }
    function getNameFromPath(strFilepath) {
         var objRE = new RegExp(/([^\/\\]+)$/);
    var strName = objRE.exec(strFilepath);

    if (strName == null) {
             return null;
         }
    else {
             return strName[0];
         }
     }


    function ValidateFileSize(fileid) {
         try {
             var fileSize = 0;
    if (navigator.userAgent.match(/msie/i)) {
                 var obaxo = new ActiveXObject("Scripting.FileSystemObject");
    var filePath = $("#" + fileid)[0].value;
    var objFile = obaxo.getFile(filePath);
    var fileSize = objFile.size;
    fileSize = fileSize / 1048576;
             }
    else {
        fileSize = $(fileid)[0].files[0].size
                 fileSize = fileSize / 1048576;
             }

    return fileSize;
         }
    catch (e) {
        alert("Error is :" + e);
         }
     }


