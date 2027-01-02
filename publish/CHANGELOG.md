- v1.92
  - Fixes locations without an interior possibly removing parts of nearby dungeons.
  - Fixes `vegetation_reset` command not using safe zones. Thanks JPValheim!
  - Fixes `locations_remove` command not resetting terrain. Thanks JPValheim!
  - Fixes `zones_reset` not instantly destroying terrain (possibly caused terrain desync on single player). Thanks JPValheim!

- v1.91
  - Adds new parameter `attempts` to `locations_add` and `locations_restore` commands.
  - Fixes terrain operations not handling new snow timestamp. Thanks JPValheim!
  - Fixes handling of EWD location clones and blueprint locations. Thanks JPValheim!
  - Fixes `locations_add` spawning already existing unplaced locations that it didn't spawn itself. Thanks JPValheim!
  - Fixes locations_remove force using stale safe zones. Thanks Zeall!
  - Fixes missing argument check of location_register and time commands. Thanks Zeall!
  - Fixes upgrade onions not running. Thanks Zeall!

- v1.90
  - Fixes location IDs working without Expand World Data mod (which removes invalid locations).
  - Fixes `location_register` and `location_unregister` commands to also set relevant caches. Thanks JPValheim!
  - Fixes `vegetation_add` and `vegetation_reset` commands missing proper error handling. Thanks JPValheim!

- v1.89
  - Fixes unused and missing parameters in the command autocomplete. Thanks Zeall!
  - Fixes `locations_list id=` not working. Thanks Zeall!
  - Fixes `objects_count count=` not working. Thanks Zeall!
  - Fixes `location_unregister pos=` not working. Thanks Zeall!
  - Fixes errors missing for many missing or empty values. Thanks Zeall!
  - Fixes unauthorized message showing every time the console is opened (when not admin). Thanks Zeall!
  - Fixes `print=`, `filter=` and `data=` not working with a numeric data key. Thanks Zeall!
  - Fixes location resets causing nearby locations to slightly sink on single player. Thanks JPValheim!
  - Fixes zone operation clean up in some cases unloading nearby zones. Thanks JPValheim!
  - Fixes progress not always being printed for longer operations.
  - Fixes location and vegetation ID sync issues (shared code with SDC and EWD). Thanks JPValheim!

- v1.88
  - Fixed for the new update.
