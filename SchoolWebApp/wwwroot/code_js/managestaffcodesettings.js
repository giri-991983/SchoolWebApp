'use strict';

// Staff Code Settings: pick an institution, then set a code prefix for each staff role.

function staffCodeToken() {
    return $('input[name="__RequestVerificationToken"]').val();
}

function loadStaffCodeSettings() {
    const institutionId = $('#InstitutionID').val();
    if (!institutionId) {
        return;
    }

    $('#StaffCodeSettingsContainer').html('<div class="text-center py-5"><span class="spinner-border text-primary"></span></div>');

    $.get('/Staff/CodeSettings', { handler: 'Settings', institutionId: institutionId })
        .done(function (html) {
            $('#StaffCodeSettingsContainer').html(html).show();
        })
        .fail(function (xhr) {
            $('#StaffCodeSettingsContainer').empty();
            Swal.fire({ icon: 'error', title: 'Error', text: 'Failed to load staff code settings: ' + (xhr.responseText || xhr.statusText) });
        });
}

$(function () {
    const filterForm = document.getElementById('staffCodeFilterForm');

    FormValidation.formValidation(filterForm, {
        fields: {
            InstitutionID: { validators: { notEmpty: { message: 'Please select an institution.' } } }
        },
        plugins: {
            trigger: new FormValidation.plugins.Trigger(),
            bootstrap5: new FormValidation.plugins.Bootstrap5({ eleValidClass: '', eleInvalidClass: 'is-invalid', rowSelector: '.form-floating' }),
            submitButton: new FormValidation.plugins.SubmitButton(),
            autoFocus: new FormValidation.plugins.AutoFocus()
        }
    }).on('core.form.valid', loadStaffCodeSettings);

    $('#InstitutionID').on('change', function () {
        $('#StaffCodeSettingsContainer').empty();
    });

    // Upper-case as the user types, and show whether the row has unsaved changes.
    $(document).on('input', '.staff-prefix', function () {
        const $input = $(this);
        const value = $input.val().toUpperCase().replace(/[^A-Z0-9]/g, '');
        $input.val(value);

        const $next = $input.closest('tr').find('.staff-next-code');
        if (value === ($input.data('original') || '').toString()) {
            $next.text($next.data('original'));
            $input.removeClass('border-warning');
        } else {
            $next.text(value ? 'Save to update' : '-');
            $input.addClass('border-warning');
        }
    });

    $(document).on('submit', '#staffCodeSettingsForm', function (e) {
        e.preventDefault();

        const prefixes = $('.staff-prefix').map(function () { return $(this).val().trim(); }).get();
        if (prefixes.every(function (p) { return p === ''; })) {
            Swal.fire({ icon: 'warning', title: 'Nothing to save', text: 'Please enter at least one staff code prefix.' });
            return;
        }

        const data = $(this).serializeArray();
        data.push({ name: 'institutionId', value: $('#InstitutionID').val() });

        $.ajax({
            url: '/Staff/CodeSettings?handler=Save',
            type: 'POST',
            data: $.param(data),
            headers: { RequestVerificationToken: staffCodeToken() },
            success: function (response) {
                if (response.success) {
                    Swal.fire({ icon: 'success', title: 'Saved', text: response.message, timer: 1500, showConfirmButton: false });
                    loadStaffCodeSettings();
                } else {
                    Swal.fire({ icon: 'warning', title: 'Not saved', text: response.message });
                }
            },
            error: function (xhr) {
                Swal.fire({ icon: 'error', title: 'Error', text: 'Failed to save: ' + (xhr.responseText || xhr.statusText) });
            }
        });
    });
});
