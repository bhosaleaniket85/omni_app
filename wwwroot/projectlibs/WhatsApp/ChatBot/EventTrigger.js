
    $(function () {
        $("#btnAddTriggerKeyword").bind("click", function () {
            var div = $("<div />");
            div.html(GetDynamicTextBox(""));
            $("#TextBoxContainer").append(div);
        });
    $("#btnGet").bind("click", function () {
            var values = "";
    $("input[name=DynamicTriggerKeyword]").each(function () {
        values += $(this).val() + "\n";
            });
    alert(values);
        });
    $("body").on("click", ".remove", function () {
        $(this).closest("div").remove();
        });
    });
    function GetDynamicTextBox(value) {
        return '<div style="margin-bottom:7px;" class="input-group"><input type="text" name="DynamicTriggerKeyword" class="form-control form-control-sm" id="autoSizingInputGroup" value="' + value + '" />' +
        '<span class="input-group-text remove"><i class="fa fa-remove"></i></span></div>';
    }
    var _nodeId = $('#NodeId').val();
    $("#btnSaveTriggerEvent").click(function () {
        debugger;
    var dataToPost = JSON.stringify($("#frmTriggerEvent").serializeObject());
    var formData = new FormData();
    var values = "";
    $("input[name=DynamicTriggerKeyword]").each(function () {
        values += $(this).val() + "|";
        });

    if (values == "") {
        Swal.fire({ title: 'Keyword', html: 'Please mention at least one keyword.' });
    return;
        }
    var e = document.getElementById("ddlTriggerCondition");
    var botId = getUrlVars()["id"].replace('#', '');
    formData.append("DynamicTriggerKeyword", values);
    formData.append("botid", botId);
    formData.append("TriggerCondition", e.value);
    formData.append("NodeId", _nodeId);
    $.ajax({
        url: '/WAMessage/WAChatBotFlowBuilder/SaveTriggerEvent',
    type: "POST",
    data: formData,
    processData: false,
    contentType: false,
    success: function (data) {
                debugger;
    if (data != null && data != "" && data != undefined && data.status == true) {
        Swal.fire({ title: 'Trigger Keyword', html: data.Message, icon: 'success' })

                    var dvBotTriggerKeywords = document.getElementById('dvBotTriggerKeywords');
    var welcomeTriggerKeyword = "On Message contains like : " + values.replaceAll("|", ", ");
    dvBotTriggerKeywords.innerHTML = welcomeTriggerKeyword;
    editor.drawflow.drawflow.Home.data[_nodeId].html = '<div id="dvWelcomeMessageBox">' + document.getElementById('dvWelcomeMessageBox').innerHTML + '</div>';
    flowChat.UpdateFlowData();
                } else {
        alert(data.Message);
                }
            },
    failure: function (response) {
        // alert(response.responseText);
    },
    error: function (xhr, ajaxOptions, thrownError) {
        //alert(xhr.status);
    }
        });
    });
    $.fn.serializeObject = function () {
        var o = { };
    var a = this.serializeArray();
    $.each(a, function () {
            if (o[this.name] !== undefined) {
                if (!o[this.name].push) {
        o[this.name] = [o[this.name]];
                }
    o[this.name].push(this.value || '');
            } else {
        o[this.name] = this.value || '';
            }
        });
    return o;
    };



