# Infinite GT

A quiet, premium first-person drive through European forested foothills. One road, a rear-engined flat-six sports car, clear late afternoon and rain. No race structure.

Implementation sequence: physical car and driver view on a test surface; composed finite hero road with sourced vegetation and materials; responsive sound; reuse the road in deterministic streamed chunks with origin rebasing; light traffic, weather, menus; standalone verification.

Modules: vehicle/drivetrain and input; cockpit/camera; road sampling and streamed environment; atmosphere/audio; session UI. Serialized scene references hold imported assets. Road sampling uses global double route distance; rendering stays local. Telemetry records wheel contact/slip and acceleration milestones.

Visual priorities: 6.2 m asphalt, low driver eye, detailed dark cockpit, cool distant ridges, irregular forest edges, muted markings and credible exposure. Legal surrogate car geometry is acceptable; unverified Porsche assets are not.
