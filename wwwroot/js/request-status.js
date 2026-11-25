/*
 * HOMEmind - request statuses and business rules (front-end contract)
 *
 * This file is the single place that defines:
 *   1. the request status codes (the same codes are used by the SQL CHECK on
 *      ServiceRequests.Status and by the ASP.NET API),
 *   2. the two request flows (independent technician / authorized agent),
 *   3. the numbers behind the business rules (response windows, caps, thresholds).
 *
 * The pages only read from here, so a rule can be changed in one place.
 */
(function () {
  'use strict';

  const RULES = {
    providerResponseMinutes: 10,     // an independent technician must accept or decline
    centerResponseHours: 4,          // an authorized agent must confirm coverage / assign
    estimateValidHours: 48,          // an estimate expires if the customer does not answer
    invoiceOverEstimatePercent: 10,  // final invoice may exceed the approved estimate by this much
    problemReportDays: 14,           // free "report a problem" window after completion
    trialDays: 30,                   // free trial for technicians and agents
    technicianMonthlyJOD: 20,        // technician subscription after the trial
    agentMonthlyJOD: 30,             // authorized agent subscription after the trial
    companyApprovalThresholdJOD: 100 // company estimates above this need manager approval
  };

  const STATUS = {
    new:               { label: 'Request sent',                       tone: 'info'   },
    matching:          { label: 'Waiting for the technician to accept', tone: 'info'   },
    no_provider_found: { label: 'The technician did not accept',       tone: 'warn'   },
    center_review:     { label: 'Center is checking coverage',        tone: 'info'   },
    center_assigned:   { label: 'Center technician assigned',         tone: 'info'   },
    unable_to_resolve: { label: 'Center could not resolve it',        tone: 'warn'   },
    accepted:          { label: 'Provider accepted',                  tone: 'info'   },
    estimate_sent:     { label: 'Estimate waiting for approval',      tone: 'warn'   },
    estimate_approved: { label: 'Estimate approved',                  tone: 'ok'     },
    estimate_rejected: { label: 'Estimate rejected',                  tone: 'danger' },
    in_progress:       { label: 'Work in progress',                   tone: 'info'   },
    waiting_parts:     { label: 'Waiting for spare parts',            tone: 'warn'   },
    completed:         { label: 'Work completed',                     tone: 'ok'     },
    payment_reported:  { label: 'Payment reported, awaiting provider',tone: 'warn'   },
    paid:              { label: 'Payment confirmed',                  tone: 'ok'     },
    rated:             { label: 'Rated',                              tone: 'ok'     },
    cancelled:         { label: 'Cancelled',                          tone: 'danger' },
    problem_reported:  { label: 'Problem reported',                   tone: 'warn'   }
  };

  // Stages shown on the timeline. Side statuses map onto the closest stage.
  const FLOWS = {
    independent: [
      ['new',               'Request sent',        'Your request reached HOMEmind.'],
      ['matching',          'Technician confirms', 'The technician you chose has 10 minutes to accept.'],
      ['accepted',          'Provider accepted',   'A technician accepted and will inspect the device.'],
      ['estimate_sent',     'Estimate',            'The technician sends an estimate. Nothing starts before you approve it.'],
      ['estimate_approved', 'Estimate approved',   'The repair is allowed to start.'],
      ['in_progress',       'Work in progress',    'The technician is repairing and testing the device.'],
      ['completed',         'Work completed',      'You confirm the work is done.'],
      ['paid',              'Payment confirmed',   'You pay the technician directly. The technician confirms receipt.'],
      ['rated',             'Rated',               'You rate the service. You can report a problem for 14 days.']
    ],
    center: [
      ['new',             'Request sent',          'Your request reached the brand\u2019s authorized agent.'],
      ['center_review',   'Coverage check',        'The center checks that the fault is covered by the warranty.'],
      ['center_assigned', 'Technician assigned',   'The center assigned one of its own technicians.'],
      ['in_progress',     'Work in progress',      'The warranty repair is being done. Nothing is paid through HOMEmind.'],
      ['completed',       'Work completed',        'The center records the result and tests the device.'],
      ['rated',           'Rated',                 'You rate the service.']
    ]
  };

  const SIDE_TO_STAGE = {
    no_provider_found: 'matching',
    unable_to_resolve: 'center_assigned',
    estimate_rejected: 'estimate_sent',
    payment_reported:  'paid',
    waiting_parts:     'in_progress',
    problem_reported:  'rated',
    cancelled:         null
  };

  // Labels that the demo pages and older scripts use -> status codes
  const LEGACY = {
    'Request received':                       'new',
    'Awaiting technician confirmation':       'matching',
    'Finding an available technician':        'matching',
    'Finding Technician':                     'matching',
    'Finding Independent Technician':         'matching',
    'Technician did not accept':              'no_provider_found',
    'Sent to authorized agent':      'center_review',
    'Assigned to center technician':          'center_assigned',
    'Technician Selection Needed':            'unable_to_resolve',
    'Accepted by technician':                 'accepted',
    'Technician Assigned':                    'accepted',
    'Estimate waiting for approval':          'estimate_sent',
    'In Progress':                            'in_progress',
    'Completed':                              'completed'
  };
  const LEGACY_LC = {};
  Object.keys(LEGACY).forEach(function (k) { LEGACY_LC[k.toLowerCase()] = LEGACY[k]; });

  function toCode(value) {
    if (!value) return 'new';
    if (STATUS[value]) return value;
    const text = String(value).trim();
    if (/^Assigned to /i.test(text)) return 'accepted';
    return LEGACY_LC[text.toLowerCase()] || 'new';
  }

  function stageIndex(route, code) {
    const flow = FLOWS[route] || FLOWS.independent;
    const stage = Object.prototype.hasOwnProperty.call(SIDE_TO_STAGE, code) ? SIDE_TO_STAGE[code] : code;
    if (stage === null) return -1;
    const i = flow.findIndex(item => item[0] === stage);
    return i < 0 ? 0 : i;
  }

  window.HM_RULES = RULES;
  window.HM_STATUS = {
    STATUS: STATUS,
    FLOWS: FLOWS,
    toCode: toCode,
    stageIndex: stageIndex,
    label: code => (STATUS[toCode(code)] || STATUS.new).label,
    tone:  code => (STATUS[toCode(code)] || STATUS.new).tone
  };
})();
