import { useState, useEffect, useCallback } from "react";

import {

  fetchBookmarks,

  toggleBookmark as toggleBookmarkApi,

} from "../../src/api/bookmarksApi";



export function useBookmarks() {

  const [bookmarks, setBookmarks] = useState([]);

  const [loading, setLoading] = useState(true);



  const refresh = useCallback(async () => {

    setLoading(true);

    try {

      const items = await fetchBookmarks();

      setBookmarks(items);

    } catch {

      setBookmarks([]);

    } finally {

      setLoading(false);

    }

  }, []);



  useEffect(() => {

    refresh();

  }, [refresh]);



  const toggleBookmark = useCallback(

    async (provider) => {

      const userId = provider?.id ?? provider?.userId ?? provider?.targetUserId;

      if (!userId)
      {
        return false;
      }



      try {

        const result = await toggleBookmarkApi(userId);

        await refresh();

        return Boolean(result?.isBookmarked);

      } catch {

        return false;

      }

    },

    [refresh]

  );



  const isBookmarked = useCallback(

    (userId) =>

      bookmarks.some((b) => String(b.targetUserId ?? b.userId) === String(userId)),

    [bookmarks]

  );



  const removeBookmark = useCallback(

    async (bookmarkIdOrUserId) => {

      const bookmark = bookmarks.find(

        (b) =>

          String(b.id) === String(bookmarkIdOrUserId) ||

          String(b.targetUserId) === String(bookmarkIdOrUserId)

      );

      if (!bookmark)
      {
        return;
      }



      await toggleBookmarkApi(bookmark.targetUserId ?? bookmark.userId);

      await refresh();

    },

    [bookmarks, refresh]

  );



  return {

    bookmarks,

    count: bookmarks.length,

    loading,

    refresh,

    toggleBookmark,

    isBookmarked,

    removeBookmark,

  };

}


