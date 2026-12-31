-- D-616: remove the three duplicate bunkie sub-room rows; the parent 'bunkies' place stays.
DELETE FROM SceneAssets
WHERE Id IN (
  'd4e5f6a7b8c94abb22aabbccddeeff04',  -- bunkie-one
  'e5f6a7b8c9da4bcc33aabbccddeeff05',  -- bunkie-two
  'f6a7b8c9daeb4cdd44aabbccddeeff06'   -- bunkie-three
);
SELECT changes() AS deleted;